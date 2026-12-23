using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>The kinds of view of a mezzanine, in the order an insertion lays them out.</summary>
    public enum MezzanineViewKind
    {
        /// <summary>The plan: of the ground (number 0) or of a floor (from 1).</summary>
        Plan = 0,

        /// <summary>The cut across the lines at a cell (from 1).</summary>
        Section = 1,

        /// <summary>One line seen from the aisle before it; the number is the id of the line.</summary>
        FrontUp = 2,

        /// <summary>One line seen from the aisle after it.</summary>
        FrontDown = 3,

        /// <summary>The side of one line, at its fullest front.</summary>
        Lateral = 4,

        /// <summary>The plan of one line.</summary>
        LinePlan = 5,
    }

    /// <summary>Which view of a mezzanine: its kind and its number, the two things its envelope says.</summary>
    public readonly record struct MezzanineViewKey(MezzanineViewKind Kind, int Number)
    {
        /// <summary>Whether the view is of one line, so its number is the id of a line.</summary>
        public bool IsOfLine => Kind != MezzanineViewKind.Plan && Kind != MezzanineViewKind.Section;
    }

    /// <summary>What a shape of a view stands for; each one has its layer.</summary>
    public enum MezzanineShapeKind
    {
        /// <summary>The cover of a floor.</summary>
        Floor = 0,

        /// <summary>The floor of the structure next to the mezzanine, where an edge gives to one.</summary>
        NextFloor = 1,

        /// <summary>A cargador of sheet steel: none is drawn since the entrepaños hold the floors, which are blocks of the library. Kept so its layer keeps its number.</summary>
        Joist = 2,

        /// <summary>An IPR beam from post to post.</summary>
        AisleBeam = 3,

        /// <summary>A stair or a pallet gate.</summary>
        Access = 4,

        /// <summary>A post that rises as railing, or the rails along a line.</summary>
        Railing = 5,

        /// <summary>What a load level carries that is not a parrilla: a sheet steel shelf or MDF.</summary>
        Shelf = 6,

        /// <summary>The nylon net around the mezzanine.</summary>
        Net = 7,

        /// <summary>What there is at the end of an aisle, or at the face of a front, in place of the railing: a door, an elevator, another mezzanine, a wall or a way through.</summary>
        AisleEnd = 8,
    }

    /// <summary>A piece the library has no block for: the outline of a rectangle between two corners, or the line between two points.</summary>
    public readonly record struct MezzanineShape(MezzanineShapeKind Kind, double X1, double Y1, double X2, double Y2, bool IsArea);

    /// <summary>
    /// One view of a mezzanine, ready to draw: what the drawer of the cabeceras places (blocks, texts and dimensions), the shapes of the pieces
    /// with no block, its box and the end of the name of its block.
    /// </summary>
    public sealed record MezzanineView(MezzanineViewKey Key, string Caption, string BlockSuffix, HeaderRunPlan Plan, IReadOnlyList<MezzanineShape> Shapes,
        double MinX, double MinY, double MaxX, double MaxY);

    /// <summary>A view and how far from the insertion point its origin goes: to the right, and up.</summary>
    public sealed record MezzaninePlacedView(MezzanineView View, double OffsetX, double OffsetY);

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the views of a mezzanine. The lines are drawn by the builders of the Selectivo, each run on its own, and moved to
    /// their place; the mezzanine adds what is between them. A plan is read with the cells from left to right and the first line at the top: the
    /// plan of a Selectivo (depth along X, fronts along Y) turned a quarter to the right.
    /// </summary>
    public static class MezzanineViews
    {
        /// <summary>The room between two views of an insertion (inches): ten feet.</summary>
        public const double Gap = 120;

        public const double TextHeight = SelectiveAnnotations.TextHeight;

        public const double TitleHeight = 12;

        private const string PlanView = "PLANTA";
        private const string GroupPrefix = "MEZ";
        private const double AisleBeamHeight = 6;
        private const double AisleBeamWidth = 4;
        private const double NextFloorWidth = 24;
        private const double StairStep = 12;
        private const double ShelfThickness = 0.6;
        private const double NetGap = 3;
        private const double WallDepth = 6;
        private const double DoorDepth = 3;
        private const double BoxDepth = 36;
        private const double ArrowLength = 18;
        private const double ArrowHead = 5;
        private const double ElevationStep = 24; // I-91: between the columns of the elevations of «Detallado»

        /// <summary>The views a new mezzanine is offered with: the plans of the ground and of every floor and a cut by its first cell with a front.</summary>
        public static IReadOnlyList<MezzanineViewKey> DefaultKeys(MezzanineRack rack)
        {
            var keys = new List<MezzanineViewKey>();
            for (var floor = 0; floor <= (rack?.FloorCount ?? 0); floor++) keys.Add(new MezzanineViewKey(MezzanineViewKind.Plan, floor));
            var cell = rack == null ? -1 : Enumerable.Range(0, rack.CellCount).Where(one => Enumerable.Range(0, rack.Lines.Count).Any(line => MezzanineRules.Has(rack, line, one))).DefaultIfEmpty(-1).First();
            if (cell >= 0) keys.Add(new MezzanineViewKey(MezzanineViewKind.Section, cell + 1));
            return keys;
        }

        /// <summary>The views one line can have.</summary>
        public static IReadOnlyList<MezzanineViewKind> KindsOf(MezzanineLineKind kind) => kind == MezzanineLineKind.Posts
            ? new[] { MezzanineViewKind.FrontUp }
            : new[] { MezzanineViewKind.FrontUp, MezzanineViewKind.FrontDown, MezzanineViewKind.Lateral, MezzanineViewKind.LinePlan };

        /// <summary>The line a view is of, by its id; -1 when the mezzanine has no such line.</summary>
        public static int LineOf(MezzanineRack rack, int id)
        {
            for (var line = 0; line < rack.Lines.Count; line++)
                if (rack.Lines[line].Id == id) return line;
            return -1;
        }

        /// <summary>I-91 (ADR-0035): the family of dimensions of a kind of view: the fronts of the lines, the cuts and the sides, or the plans.</summary>
        public static DimensionViewKind FamilyOf(MezzanineViewKind kind) => kind switch
        {
            MezzanineViewKind.Plan or MezzanineViewKind.LinePlan => DimensionViewKind.Planta,
            MezzanineViewKind.Section or MezzanineViewKind.Lateral => DimensionViewKind.Lateral,
            _ => DimensionViewKind.Frontal,
        };

        /// <summary>I-91: how many dimensions a kind of view draws: the level of the mezzanine where its family has them, and none where it does not.</summary>
        public static DimensionDetail DetailOf(MezzanineRack rack, MezzanineViewKind kind) =>
            DimensionViewPolicy.EffectiveDetail(rack?.Dimensions ?? DimensionDetail.Standard, rack?.DimensionViews, FamilyOf(kind));

        /// <summary>Whether the mezzanine has that view: the floor, a cell with fronts, or a line with fronts that can be seen that way.</summary>
        public static bool Has(MezzanineRack rack, MezzanineViewKey key)
        {
            if (rack == null) return false;
            if (key.Kind == MezzanineViewKind.Plan) return key.Number >= 0 && key.Number <= rack.FloorCount;
            if (key.Kind == MezzanineViewKind.Section)
                return key.Number >= 1 && key.Number <= rack.CellCount && Enumerable.Range(0, rack.Lines.Count).Any(line => MezzanineRules.Has(rack, line, key.Number - 1));
            var one = LineOf(rack, key.Number);
            return one >= 0 && KindsOf(rack.Lines[one].Kind).Contains(key.Kind) && rack.Lines[one].Cells.Any(cell => cell != null);
        }

        /// <summary>The name of a view in the window: «Planta del Piso 2», «Corte por la celda 3», «Frontal de la línea A, cara de arriba»…</summary>
        public static string CaptionOf(MezzanineRack rack, MezzanineViewKey key)
        {
            var line = key.IsOfLine && rack != null ? LineOf(rack, key.Number) : -1;
            var name = line < 0 ? key.Number.ToString(CultureInfo.InvariantCulture) : rack.Lines[line].Name;
            return key.Kind switch
            {
                MezzanineViewKind.Plan => key.Number == 0 ? "Planta general" : "Planta del Piso " + key.Number.ToString(CultureInfo.InvariantCulture),
                MezzanineViewKind.Section => "Corte por la celda " + key.Number.ToString(CultureInfo.InvariantCulture),
                MezzanineViewKind.FrontUp => "Frontal de la línea " + name + (line >= 0 && rack.Lines[line].Kind == MezzanineLineKind.Posts ? string.Empty : ", cara de arriba"),
                MezzanineViewKind.FrontDown => "Frontal de la línea " + name + ", cara de abajo",
                MezzanineViewKind.Lateral => "Lateral de la línea " + name,
                _ => "Planta de la línea " + name,
            };
        }

        private static string SuffixOf(MezzanineViewKey key)
        {
            var number = key.Number.ToString(CultureInfo.InvariantCulture);
            return key.Kind switch
            {
                MezzanineViewKind.Plan => key.Number == 0 ? "_PLANTA" : "_PLANTA_PISO_" + number,
                MezzanineViewKind.Section => "_CORTE_C" + number,
                MezzanineViewKind.FrontUp => "_FRONTAL_L" + number,
                MezzanineViewKind.FrontDown => "_FRONTAL_POSTERIOR_L" + number,
                MezzanineViewKind.Lateral => "_LATERAL_L" + number,
                _ => "_PLANTA_L" + number,
            };
        }

        /// <summary>One view of a mezzanine with no errors, with its title, its names and its dimensions.</summary>
        public static MezzanineView Build(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            if (!Has(assembly.Rack, key)) throw new ArgumentOutOfRangeException(nameof(key), key, "El mezzanine no tiene esa vista.");
            return key.Kind switch
            {
                MezzanineViewKind.Plan => Plan(assembly, key),
                MezzanineViewKind.Section => Section(assembly, key),
                MezzanineViewKind.Lateral => Lateral(assembly, key),
                MezzanineViewKind.LinePlan => LinePlan(assembly, key),
                _ => Front(assembly, key),
            };
        }

        /// <summary>
        /// The views laid out as a sheet, in the order they come, the first with its origin at the insertion point: the plans in one row; under them, the cuts in a
        /// column and, at its right, a table with one row for each line and one column for each of its views. The ones of a row have one ground, and the ones of a
        /// column one left side, so what is over another is the same place of the mezzanine.
        /// </summary>
        public static IReadOnlyList<MezzaninePlacedView> Arrange(IEnumerable<MezzanineView> views)
        {
            var all = views?.ToList() ?? new List<MezzanineView>();
            var (xs, ys) = (new Dictionary<MezzanineView, double>(), new Dictionary<MezzanineView, double>());
            var (right, bottom) = (0.0, 0.0);
            double Column(IReadOnlyCollection<MezzanineView> column, double left)
            {
                var offset = left - column.Min(view => view.MinX);
                foreach (var view in column) xs[view] = offset;
                return offset + column.Max(view => view.MaxX) + Gap;
            }

            double Row(IReadOnlyCollection<MezzanineView> row, double top)
            {
                var offset = top - row.Max(view => view.MaxY);
                foreach (var view in row) ys[view] = offset;
                return offset + row.Min(view => view.MinY) - Gap;
            }

            var plans = all.Where(view => view.Key.Kind == MezzanineViewKind.Plan).ToList();
            foreach (var plan in plans) right = Column(new[] { plan }, right);
            if (plans.Count > 0) bottom = Row(plans, 0);

            var cuts = all.Where(view => view.Key.Kind == MezzanineViewKind.Section).ToList();
            right = cuts.Count > 0 ? Column(cuts, 0) : 0;
            var under = bottom;
            foreach (var cut in cuts) under = Row(new[] { cut }, under);

            var lines = all.Where(view => view.Key.IsOfLine).ToList();
            foreach (var kind in lines.GroupBy(view => view.Key.Kind).OrderBy(kind => kind.Key)) right = Column(kind.ToList(), right);
            under = bottom;
            foreach (var line in lines.GroupBy(view => view.Key.Number)) under = Row(line.ToList(), under);

            return all.Select(view => new MezzaninePlacedView(view, xs[view] - xs[all[0]], ys[view] - ys[all[0]])).ToList();
        }

        /// <summary>
        /// The cells whose cuts are equal, from left to right: one group for each different cut, with all its cells, from 0. What changes a cut is what its lines and
        /// its aisles have in the cell and at the posts of its sides, never the length of its largueros.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<int>> CutsOf(MezzanineRack rack)
        {
            var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var order = new List<List<int>>();
            foreach (var cell in Enumerable.Range(0, rack.CellCount).Where(cell => Has(rack, new MezzanineViewKey(MezzanineViewKind.Section, cell + 1))))
            {
                var signature = CutSignature(rack, cell);
                if (!groups.TryGetValue(signature, out var group)) order.Add(groups[signature] = group = new List<int>());
                group.Add(cell);
            }

            return order;
        }

        private static string CutSignature(MezzanineRack rack, int cell)
        {
            var text = new System.Text.StringBuilder();
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                text.Append('|');
                if (!MezzanineRules.Has(rack, line, cell)) continue;
                text.Append(rack.Lines[line].Cells[cell]).Append('/').Append(MezzanineRules.FrameAt(rack, line, cell).Id);
                foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                {
                    text.Append('/').Append(MezzanineRules.HasRailing(rack, line, cell, face) || MezzanineRules.HasRailing(rack, line, cell + 1, face) ? 'b' : '-');
                    text.Append(MezzanineRails.IsAlong(rack, line, cell, MezzanineRails.Ground, face) ? 'b' : '-');
                    for (var floor = 0; floor < rack.FloorCount; floor++)
                        text.Append((int)MezzanineRules.BeamAt(rack, line, cell, floor, face)).Append(MezzanineRails.IsAlong(rack, line, cell, floor, face) ? 'b' : '-');
                }

                text.Append('/').Append(string.Join(",", BracesOf(rack, line, cell)));
            }

            for (var aisle = 0; aisle <= rack.Lines.Count; aisle++)
            {
                var hasSeparators = !MezzanineRules.IsEdge(rack, aisle) && IsBetweenCuts(rack, aisle, cell);
                text.Append('|').Append(hasSeparators && MezzanineRules.SeparatedPosts(rack, aisle).Contains(cell) ? 's' : '-');
                for (var floor = 0; floor < rack.FloorCount; floor++)
                {
                    var posts = hasSeparators ? CutPosts(rack, aisle, floor, cell) : Array.Empty<int>();
                    text.Append(MezzanineRules.HasFloor(rack, aisle, cell, floor) ? 'p' : '-').Append(posts.Count > 0 ? 'b' : '-');
                    if (posts.Count > 0 && rack.Lines[aisle - 1].Kind == MezzanineLineKind.Posts) // they start where the reinforcement of each post says
                        text.Append(string.Join(",", posts.Select(post => MezzanineRules.SingleReinforcementAt(rack, aisle - 1, post, double.PositiveInfinity)).Distinct().OrderBy(height => height).Select(MezzanineNumbers.Plain)));
                }
            }

            return text.ToString();
        }

        // ------------------------------------------------------------------ the plans

        private static MezzanineView Plan(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            var rack = assembly.Rack;
            var sheet = new Sheet(DetailOf(rack, key.Kind));
            var floor = key.Number - 1;
            var keep = floor < 0 ? MezzanineParts.LoadsOf(0) : MezzanineParts.FloorAt(floor);
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                AddLinePlan(sheet, assembly, line, keep, assembly.LineYs[line]);
                AddPlanReinforcements(sheet, assembly, line, floor < 0 ? 0.0 : assembly.FloorY(floor));
                if (floor < 0) AddPlanShelves(sheet, assembly, line, assembly.LineYs[line]);
            }

            AddPlanSeparators(sheet, assembly);
            if (floor >= 0) AddPlanFloor(sheet, assembly, floor);
            AddPlanRails(sheet, assembly, floor);
            if (floor >= 0) AddPlanEnds(sheet, assembly, floor);
            AddPlanOpenings(sheet, assembly, floor);

            if (floor >= 0 && floor == rack.FloorCount - 1) AddPlanRailing(sheet, assembly);
            foreach (var access in rack.Accesses)
                if (access.To == key.Number || (access.Kind == MezzanineAccessKind.Stair && access.From == key.Number)) AddAccess(sheet, assembly, access);

            var (left, right, width) = (assembly.Left, assembly.Right, assembly.Width);
            if (rack.Net) sheet.Area(MezzanineShapeKind.Net, left - NetGap, -width - NetGap, right + NetGap, NetGap);
            for (var cell = 0; cell < rack.CellCount; cell++)
                sheet.Text(SelectiveAnnotations.Num(cell + 1), PlanView, (assembly.PostXs[cell] + assembly.PostXs[cell + 1]) / 2, 12, TextHeight);
            for (var line = 0; line < rack.Lines.Count; line++)
                sheet.Text(rack.Lines[line].Name, PlanView, -TextHeight * (rack.Lines[line].Name.Length / 2.0 + 1), -(assembly.LineYs[line] + assembly.DepthOf(line) / 2), TextHeight);

            var (minX, maxX, minY, maxY) = (Math.Min(sheet.MinX, -24), Math.Max(sheet.MaxX, right), Math.Min(sheet.MinY, -width), Math.Max(sheet.MaxY, 18));
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                var top = assembly.LineYs[line];
                if (IsMeasured(rack, line)) sheet.Measure(DimensionDetail.Standard, PlanView, right, -top, right, -(top + assembly.DepthOf(line)), maxX - right + 24);
                if (line > 0) sheet.Measure(DimensionDetail.Standard, PlanView, right, -(assembly.LineYs[line - 1] + assembly.DepthOf(line - 1)), right, -top, maxX - right + 24);
            }

            for (var cell = 0; cell < rack.CellCount; cell++) sheet.Measure(DimensionDetail.Standard, PlanView, assembly.PostXs[cell], -width, assembly.PostXs[cell + 1], -width, minY + width - 24);
            sheet.Measure(DimensionDetail.Minimal, PlanView, left, -width, right, -width, minY + width - sheet.Out(48, 24));
            sheet.Measure(DimensionDetail.Minimal, PlanView, left, 0, left, -width, minX - left - 24);
            sheet.Text(NameOf(rack) + ": " + Lower(CaptionOf(rack, key)) + (floor >= 0 && MezzanineAreas.Of(assembly, floor) is var (racks, aisles) ? " · " + MezzanineAreas.Text(racks + aisles) : string.Empty),
                PlanView, (left + right) / 2, maxY + 18, TitleHeight);
            return sheet.View(rack, key, minX - 48, minY - 72, maxX + 48, maxY + 36);
        }

        // The depth of a line of posts is the post itself: its text does not fit and would lie over the one of the next aisle.
        private static bool IsMeasured(MezzanineRack rack, int line) => rack.Lines[line].Kind == MezzanineLineKind.Rack;

        private static MezzanineView LinePlan(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            var rack = assembly.Rack;
            var sheet = new Sheet(DetailOf(rack, key.Kind));
            var line = LineOf(rack, key.Number);
            AddLinePlan(sheet, assembly, line, MezzanineParts.LoadsOf(0), 0);
            AddPlanShelves(sheet, assembly, line, 0);
            var (first, last) = SpanOf(rack, line);
            var (left, right, depth) = (assembly.PostXs[first] - rack.PostPeralte / 2, assembly.PostXs[last + 1] + rack.PostPeralte / 2, assembly.DepthOf(line));
            for (var cell = first; cell <= last; cell++)
            {
                sheet.Text(SelectiveAnnotations.Num(cell + 1), PlanView, (assembly.PostXs[cell] + assembly.PostXs[cell + 1]) / 2, 12, TextHeight);
                sheet.Measure(DimensionDetail.Standard, PlanView, assembly.PostXs[cell], -depth, assembly.PostXs[cell + 1], -depth, -24);
            }

            sheet.Measure(DimensionDetail.Minimal, PlanView, left, -depth, right, -depth, -sheet.Out(48, 24));
            sheet.Measure(DimensionDetail.Minimal, PlanView, left, 0, left, -depth, -24);
            sheet.Text(NameOf(rack) + ": " + Lower(CaptionOf(rack, key)), PlanView, (left + right) / 2, 36, TitleHeight);
            return sheet.View(rack, key, left - 48, -depth - 72, right + 24, 54);
        }

        // One line in the plan, with the largueros asked; a line of posts keeps only its front half.
        private static void AddLinePlan(Sheet sheet, MezzanineAssembly assembly, int line, Func<MezzanineStackRow, bool> keep, double at)
        {
            var posts = assembly.Rack.Lines[line].Kind == MezzanineLineKind.Posts;
            foreach (var (first, last) in MezzanineRules.RunsOf(assembly.Rack, line))
            {
                var plan = new SelectivePlantaBuilder().BuildPlan(assembly.SystemOf(line, first, last, keep), assembly.Catalog);
                foreach (var group in plan.Headers)
                    sheet.Group(group.Instances.Where(piece => !posts || IsFrontPost(piece)).Select(piece => Turned(piece, 0, 0)).ToList(),
                        group.Placements.Select(place => (assembly.PostXs[first] + place.InsertionY, -(at + place.InsertionX))));
                foreach (var piece in plan.LooseInstances)
                    if (!posts || IsFrontPost(piece)) sheet.Piece(Turned(piece, at, assembly.PostXs[first]));
            }
        }

        // The reinforcement of each single post, behind it, where it goes as high as what the plan shows: the plan of a Selectivo has none.
        private static void AddPlanReinforcements(Sheet sheet, MezzanineAssembly assembly, int line, double y)
        {
            foreach (var posts in Enumerable.Range(0, assembly.Rack.CellCount + 1).Where(post => MezzanineRules.HasPost(assembly.Rack, line, post) && MezzanineRules.SingleReinforcementAt(assembly.Rack, line, post, assembly.Height) > y)
                         .GroupBy(post => MezzanineRules.FrameAt(assembly.Rack, line, post)))
            {
                var id = assembly.CabeceraAt(line, posts.First()).LeftPost.ReinforcementCatalogId;
                var block = assembly.Catalog.Blocks.FindBlock(id, PlanView)?.BlockName;
                if (string.IsNullOrWhiteSpace(block)) continue;
                var piece = new HeaderBlockInstance { Role = HeaderBlockRole.Post, PieceId = id, BlockName = block, View = PlanView, Insertion = new Point2D(0, 0), ConnectionAnchor = new Point2D(0, 0) };
                piece.DynamicParameters[SelectiveRackDefaults.PeralteParam] = assembly.Rack.PostPeralte;
                sheet.Group(new[] { Turned(piece, 0, 0) }, posts.Select(post => (assembly.PostXs[post], -(assembly.LineYs[line] + MezzanineRules.PostDepth))));
            }
        }

        // The shelves under Floor 1 that are not a parrilla, one outline for each front: the ones of its levels are one over another.
        private static void AddPlanShelves(Sheet sheet, MezzanineAssembly assembly, int line, double at)
        {
            for (var cell = 0; cell < assembly.Rack.CellCount; cell++)
                if (MezzanineRules.TypeAt(assembly.Rack, line, cell) is MezzanineFrontType type && type.Sections[0].Any(MezzanineRules.HasShelf))
                    sheet.Area(MezzanineShapeKind.Shelf, assembly.PostXs[cell] + assembly.Rack.PostPeralte / 2, -(at + assembly.DepthOf(line)), assembly.PostXs[cell + 1] - assembly.Rack.PostPeralte / 2, -at);
        }

        // The ones of an elevation: from post to post in a front, from one post to the other in a cut.
        private static void AddShelves(Sheet sheet, MezzanineAssembly assembly, int line, int cell, double x1, double x2)
        {
            if (!(MezzanineRules.TypeAt(assembly.Rack, line, cell) is MezzanineFrontType type)) return;
            foreach (var row in MezzanineRules.StackOf(assembly.Rack, assembly.Grid, type))
                if (!row.IsFloor && MezzanineRules.HasShelf(type.Sections[row.Section][row.Index]))
                    sheet.Area(MezzanineShapeKind.Shelf, x1, assembly.SurfaceOver(row.Y), x2, assembly.SurfaceOver(row.Y) + ShelfThickness);
        }

        private static void AddPlanSeparators(Sheet sheet, MezzanineAssembly assembly)
        {
            if (assembly.Rack.SeparatorsPerFrame <= 0) return;
            for (var aisle = 1; aisle < assembly.Rack.Lines.Count; aisle++)
                foreach (var post in MezzanineRules.SeparatedPosts(assembly.Rack, aisle))
                    AddPlanSeparators(sheet, assembly, aisle, post, MezzanineSeparator.Formed, assembly.SeparatorLevels(aisle, post));
        }

        // The ones at a post, one over another, are one line in the plan: two, where some are over the reinforcement of a single post.
        private static void AddPlanSeparators(Sheet sheet, MezzanineAssembly assembly, int aisle, int post, MezzanineSeparator separator, IReadOnlyList<double> ys)
        {
            foreach (var place in ys.Select(y => assembly.SeparatorAcross(separator, aisle, post, y)).Distinct()) AddPlanSeparator(sheet, assembly, aisle - 1, post, separator, place);
        }

        private static void AddPlanSeparator(Sheet sheet, MezzanineAssembly assembly, int line, int post, MezzanineSeparator separator, (double Start, double Length) place)
        {
            var catalog = assembly.Catalog;
            var id = MezzanineCatalog.IdOf(separator);
            var block = catalog.Blocks.FindBlock(id, PlanView)?.BlockName;
            if (string.IsNullOrWhiteSpace(block)) return;
            if (separator == MezzanineSeparator.Structural)
            {
                var structural = Structural(id, block, PlanView, new Point2D(place.Start, assembly.PostXs[post]), place.Length);
                structural.DynamicParameters[StructuralCabeceraIds.SeparatorPlatePeralte] = assembly.Rack.PostPeralte;
                sheet.Piece(Turned(structural, 0, 0));
                return;
            }

            var hole = SelectivePostGeometry.Resolve(catalog.ConnectionLayout.FindConnectionLayout(
                    MezzanineRules.FrameAt(assembly.Rack, line, post).PostId, DynamicRackDefaults.SeparatorPostPoint, PlanView),
                new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = assembly.Rack.PostPeralte });
            var mate = CatalogLookup.Local(catalog, id, DynamicRackDefaults.SeparatorMatePoint, PlanView);
            sheet.Piece(Turned(SelectiveSeparadorPlacement.Separador(block, PlanView, new Point2D(place.Start, assembly.PostXs[post] + hole.Y), mate, place.Length), 0, 0));
        }

        // The structural separator starts at the face of the post, with its holes on the ones of the post; the formed one goes in to them.
        private static HeaderBlockInstance Structural(string id, string block, string view, Point2D at, double length)
        {
            var piece = new HeaderBlockInstance { Role = HeaderBlockRole.Separator, PieceId = id, BlockName = block, View = view, ConnectionAnchor = at, Insertion = at };
            piece.DynamicParameters[SelectiveRackDefaults.LengthParam] = length;
            return piece;
        }

        private static void AddPlanFloor(Sheet sheet, MezzanineAssembly assembly, int floor)
        {
            var rack = assembly.Rack;
            var cells = Enumerable.Range(0, rack.CellCount).ToList();
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                var (top, bottom) = (-assembly.LineYs[line], -BackOf(assembly, line));
                foreach (var (first, last) in MezzanineRules.RunsOf(cells.Where(cell => MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor))))
                {
                    sheet.Area(MezzanineShapeKind.Floor, assembly.PostXs[first], bottom, assembly.PostXs[last + 1], top);
                }

                foreach (var (first, last) in MezzanineRules.RunsOf(cells.Where(cell => MezzanineRules.HasFloorAcross(rack, line, cell, floor))))
                    sheet.Area(MezzanineShapeKind.Floor, assembly.PostXs[first], bottom, assembly.PostXs[last + 1], top);
            }

            for (var aisle = 0; aisle <= rack.Lines.Count; aisle++)
            {
                var edge = MezzanineRules.IsEdge(rack, aisle);
                var top = aisle == 0 ? NextFloorWidth : -BackOf(assembly, aisle - 1);
                var bottom = aisle == 0 ? 0 : aisle == rack.Lines.Count ? -assembly.Width - NextFloorWidth : -assembly.LineYs[aisle];
                foreach (var (first, last) in MezzanineRules.RunsOf(cells.Where(cell => MezzanineRules.HasFloor(rack, aisle, cell, floor))))
                {
                    sheet.Area(edge ? MezzanineShapeKind.NextFloor : MezzanineShapeKind.Floor, assembly.PostXs[first], bottom, assembly.PostXs[last + 1], top);
                }

                foreach (var (first, last) in MezzanineRules.RunsOf(cells.Where(cell => MezzanineRules.HasFloorOver(rack, aisle, cell, floor))))
                    sheet.Area(MezzanineShapeKind.Floor, assembly.PostXs[first], bottom, assembly.PostXs[last + 1], top);

                foreach (var post in MezzanineRules.AisleBeamPosts(rack, aisle, floor))
                {
                    sheet.Area(MezzanineShapeKind.AisleBeam, assembly.PostXs[post] - AisleBeamWidth / 2, bottom, assembly.PostXs[post] + AisleBeamWidth / 2, -assembly.FaceAt(aisle, post, assembly.FloorY(floor)));
                }
            }

            // The entrepaños, under the cover, from one larguero to the other across the line or the aisle.
            foreach (var field in assembly.Panels.Where(field => field.Floor == floor))
                AddPanels(sheet, assembly, PlanView, field.PlanLength, -Math.PI / 2, field.Along.Select(x => (x, -field.PlanStart)));
        }

        // Entrepaños that are equal, each with its origin on a place: one block placed in all of them.
        private static void AddPanels(Sheet sheet, MezzanineAssembly assembly, string view, double length, double rotation, IEnumerable<(double X, double Y)> places)
        {
            var block = assembly.Catalog.Blocks.FindBlock(MezzaninePanels.PanelId, view)?.BlockName;
            if (string.IsNullOrWhiteSpace(block)) return;
            var origin = CatalogLookup.Local(assembly.Catalog, MezzaninePanels.PanelId, MezzaninePanels.OriginPoint, view);
            var (cos, sin) = (Math.Cos(rotation), Math.Sin(rotation));
            var at = new Point2D(-(origin.X * cos - origin.Y * sin), -(origin.X * sin + origin.Y * cos));
            var piece = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.FloorPanel, PieceId = MezzaninePanels.PanelId, BlockName = block, View = view, Insertion = at, ConnectionAnchor = new Point2D(0, 0), RotationRadians = rotation,
            };
            if (length > 0) piece.DynamicParameters[SelectiveRackDefaults.LengthParam] = Math.Round(length, 4);
            sheet.Group(new[] { piece }, places.ToList());
        }

        // The rails over a floor or over the ground: the separators across the ends of the aisles and a line at the face of each front that has largueros along it.
        private static void AddPlanRails(Sheet sheet, MezzanineAssembly assembly, int floor)
        {
            var rack = assembly.Rack;
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
                foreach (var post in floor == MezzanineRails.Ground ? Array.Empty<int>() : MezzanineRails.AislePosts(rack, aisle, floor))
                    AddPlanSeparators(sheet, assembly, aisle, post, rack.Railing.Separator, assembly.RailSeparatorYs(floor));

            if (assembly.RailBeamYs(floor).Count == 0) return; // a clear so wide that none is needed
            foreach (var (line, cell, face) in MezzanineRails.AlongAt(rack, floor))
            {
                var y = face == MezzanineFace.Up ? -assembly.LineYs[line] + 1 : -BackOf(assembly, line) - 1;
                sheet.Line(MezzanineShapeKind.Railing, assembly.PostXs[cell], y, assembly.PostXs[cell + 1], y);
            }
        }

        private static void AddPlanRailing(Sheet sheet, MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                    {
                        if (!MezzanineRules.HasRailing(rack, line, post, face)) continue;
                        var (x, y) = (assembly.PostXs[post], face == MezzanineFace.Up ? -assembly.LineYs[line] : -BackOf(assembly, line) + MezzanineRules.PostDepth);
                        sheet.Area(MezzanineShapeKind.Railing, x - rack.PostPeralte / 2 - 1, y - MezzanineRules.PostDepth - 1, x + rack.PostPeralte / 2 + 1, y + 1);
                    }
        }

        // What an aisle ends at when it is not the railing, with its name: a wall and a door, thin across the aisle; an elevator and another mezzanine, a box; and a way
        // through, two arrows. Where a stair or a gate arrives, the stair or the gate.
        private static void AddPlanEnds(Sheet sheet, MezzanineAssembly assembly, int floor)
        {
            for (var aisle = 1; aisle < assembly.Rack.Lines.Count; aisle++)
                foreach (var side in new[] { MezzanineSide.Left, MezzanineSide.Right })
                {
                    if (!(MezzanineRails.EndAt(assembly.Rack, aisle, side, floor) is (MezzanineEnd end, int post)) || end is MezzanineEnd.Railing or MezzanineEnd.Other
                        || MezzanineRails.HasAccess(assembly.Rack, aisle, side, floor)) continue;
                    var name = MezzanineCatalog.LabelOf(end);
                    var (outward, room) = (side == MezzanineSide.Left ? -1 : 1, TextHeight * (name.Length + 2));
                    var (face, top, bottom) = (assembly.PostXs[post] + outward * assembly.Rack.PostPeralte / 2, -BackOf(assembly, aisle - 1), -assembly.LineYs[aisle]);
                    var depth = end == MezzanineEnd.Wall ? WallDepth : end == MezzanineEnd.Door ? DoorDepth : end == MezzanineEnd.Entrance ? ArrowLength : room;
                    var (before, inset) = depth < room ? (depth, 0.0) : (0.0, TextHeight / 2); // a box leaves clear the names of the lines beside it
                    if (end != MezzanineEnd.Entrance) sheet.Area(MezzanineShapeKind.AisleEnd, face, bottom + inset, face + outward * depth, top - inset);
                    else
                        foreach (var y in new[] { bottom + (top - bottom) / 4, top - (top - bottom) / 4 }) Arrow(sheet, (face + outward * depth, y), (face, y));
                    sheet.Text(name, PlanView, face + outward * (before + room / 2), (top + bottom) / 2, TextHeight);
                    sheet.Reach(face + outward * (before + room), (top + bottom) / 2);
                }
        }

        // What there is at the faces of the fronts in place of the railing, as at the ends of the aisles, on the side where nothing is walked on and no deeper than what is
        // free there. A wall and another mezzanine go on from front to front.
        private static void AddPlanOpenings(Sheet sheet, MezzanineAssembly assembly, int floor)
        {
            var rack = assembly.Rack;
            if (rack.Openings.Count == 0) return;
            for (var line = 0; line < rack.Lines.Count; line++)
                foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                {
                    var runs = new List<(int First, int Last, MezzanineEnd End, bool IsOver)>();
                    for (var cell = 0; cell < rack.CellCount; cell++)
                    {
                        if (!(OpeningAt(rack, line, cell, floor, face) is MezzanineEnd end)) continue;
                        var isOver = MezzanineRails.IsOver(rack, line, cell, floor, face);
                        if (isOver && IsSameAcross(end, FacingAt(rack, line, cell, floor, face))) continue; // drawn from the other side
                        if (end is MezzanineEnd.Wall or MezzanineEnd.Mezzanine && runs.Count > 0 && runs[runs.Count - 1] is var run && (run.Last, run.End, run.IsOver) == (cell - 1, end, isOver)) runs[runs.Count - 1] = run with { Last = cell };
                        else runs.Add((cell, cell, end, isOver));
                    }

                    foreach (var (first, last, end, isOver) in runs)
                        AddPlanOpening(sheet, assembly, line, face, first, last, end, isOver, Enumerable.Range(first, last - first + 1).Any(cell => FacingAt(rack, line, cell, floor, face) is MezzanineEnd facing && !IsSameAcross(end, facing)));
                }
        }

        // What is drawn at a face in place of the railing; null for nothing: a stair or a gate that arrives there is drawn in its place.
        private static MezzanineEnd? OpeningAt(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face) =>
            MezzanineRails.FrontAt(rack, line, cell, floor, face) is var end && end != MezzanineEnd.Railing && end != MezzanineEnd.Other
            && MezzanineRails.TakesRails(rack, line, cell, floor, face) && !MezzanineRails.IsReached(rack, line, cell, floor, face) ? end : null;

        // What is drawn at the face that looks at another one across the same hole, which may be inside the rack; null for nothing.
        private static MezzanineEnd? FacingAt(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            var isOver = MezzanineRails.IsOver(rack, line, cell, floor, face);
            if (IsInside(rack, line, face, isOver)) return OpeningAt(rack, line, cell, floor, face == MezzanineFace.Up ? MezzanineFace.Down : MezzanineFace.Up);
            for (var next = isOver ? line - 1 : line + 1; next >= 0 && next < rack.Lines.Count; next += isOver ? -1 : 1)
            {
                if (!MezzanineRules.Has(rack, next, cell)) continue;
                var facing = isOver && rack.Lines[next].Kind == MezzanineLineKind.Rack ? MezzanineFace.Down : MezzanineFace.Up;
                return MezzanineRails.IsOver(rack, next, cell, floor, facing) != isOver ? OpeningAt(rack, next, cell, floor, facing) : null;
            }

            return null;
        }

        // An elevator, or another mezzanine, that both sides of a hole say is there is one only.
        private static bool IsSameAcross(MezzanineEnd end, MezzanineEnd? facing) => end is MezzanineEnd.Elevator or MezzanineEnd.Mezzanine && end == facing;

        // Whether what there is at a face is inside its rack, where there is no floor.
        private static bool IsInside(MezzanineRack rack, int line, MezzanineFace face, bool isOver) => rack.Lines[line].Kind == MezzanineLineKind.Rack && isOver != (face == MezzanineFace.Up);

        private static void AddPlanOpening(Sheet sheet, MezzanineAssembly assembly, int line, MezzanineFace face, int first, int last, MezzanineEnd end, bool isOver, bool isShared)
        {
            var rack = assembly.Rack;
            var (x1, x2) = (assembly.PostXs[first] + rack.PostPeralte / 2, assembly.PostXs[last + 1] - rack.PostPeralte / 2);
            var isInside = IsInside(rack, line, face, isOver);
            var y = isInside ? isOver ? -BackOf(assembly, line) + MezzanineRules.PostDepth : -assembly.LineYs[line] - MezzanineRules.PostDepth : isOver ? -assembly.LineYs[line] : -BackOf(assembly, line);
            var free = isInside ? assembly.DepthOf(line) - 2 * MezzanineRules.PostDepth : FreeFrom(assembly, line, first, last, isOver);
            var depth = Math.Min(isShared ? free / 2 - 1 : free, end == MezzanineEnd.Wall ? WallDepth : end == MezzanineEnd.Door ? DoorDepth : end == MezzanineEnd.Entrance ? ArrowLength : BoxDepth);
            double Out(double distance) => isOver ? y + distance : y - distance;
            var middle = (x1 + x2) / 2;
            if (end != MezzanineEnd.Entrance) sheet.Area(MezzanineShapeKind.AisleEnd, x1, Out(0), x2, Out(depth));
            else
                foreach (var x in new[] { (x1 + middle) / 2, (middle + x2) / 2 }) Arrow(sheet, (x, Out(depth)), (x, Out(0)));

            // The numbers of the cells are over the first line.
            var name = end is MezzanineEnd.Elevator or MezzanineEnd.Mezzanine ? Math.Max(depth / 2, depth - TextHeight) : Math.Max(depth + TextHeight, isOver && line == 0 ? 24 : 0);
            sheet.Text(MezzanineCatalog.LabelOf(end), PlanView, middle, Out(name), TextHeight);
            sheet.Reach(middle, Out(name + TextHeight / 2));
        }

        // How far it is from a line to the next one over or under it with a front in any of those cells.
        private static double FreeFrom(MezzanineAssembly assembly, int line, int first, int last, bool isOver)
        {
            var rack = assembly.Rack;
            for (var next = isOver ? line - 1 : line + 1; next >= 0 && next < rack.Lines.Count; next += isOver ? -1 : 1)
                if (Enumerable.Range(first, last - first + 1).Any(cell => MezzanineRules.Has(rack, next, cell)))
                    return isOver ? assembly.LineYs[line] - BackOf(assembly, next) : assembly.LineYs[next] - BackOf(assembly, line);
            return double.PositiveInfinity;
        }

        private static void Arrow(Sheet sheet, (double X, double Y) from, (double X, double Y) to)
        {
            var (dx, dy) = (Math.Sign(from.X - to.X) * ArrowHead, Math.Sign(from.Y - to.Y) * ArrowHead);
            sheet.Line(MezzanineShapeKind.AisleEnd, from.X, from.Y, to.X, to.Y);
            foreach (var side in new[] { -1, 1 }) sheet.Line(MezzanineShapeKind.AisleEnd, to.X, to.Y, to.X + dx + side * dy / 2, to.Y + dy + side * dx / 2);
        }

        // The box of an access and, in a stair, its steps: beside its line or its aisle at the left or the right, or over or under its cell.
        private static void AddAccess(Sheet sheet, MezzanineAssembly assembly, MezzanineAccess access)
        {
            var rack = assembly.Rack;
            var stair = access.Kind == MezzanineAccessKind.Stair;
            var run = stair ? Math.Max(50, assembly.RiseOf(access) * 1.1) : 14;
            var across = MezzanineRules.IsAtSide(access);
            double x1, y1, x2, y2;
            if (across)
            {
                var middle = access.InAisle ? -(assembly.LineYs[access.At] - rack.Aisles[access.At].Width / 2) : -(assembly.LineYs[access.At] + assembly.DepthOf(access.At) / 2);
                (y1, y2) = (middle - access.Width / 2, middle + access.Width / 2);
                var (first, last) = access.InAisle ? MezzanineRails.EndsOf(rack, access.At) : (0, rack.CellCount - 1);
                var (left, right) = (assembly.PostXs[first] - assembly.PostXs[0] - 30, assembly.PostXs[last + 1] + rack.PostPeralte / 2 + 12);
                (x1, x2) = access.Side == MezzanineSide.Left ? (left - run, left) : (right, right + run);
            }
            else
            {
                var middle = (assembly.PostXs[access.At] + assembly.PostXs[access.At + 1]) / 2;
                (x1, x2) = (middle - access.Width / 2, middle + access.Width / 2);
                (y1, y2) = access.Side == MezzanineSide.Top ? (24, 24 + run) : (-assembly.Width - 12 - run, -assembly.Width - 12);
            }

            sheet.Area(MezzanineShapeKind.Access, x1, y1, x2, y2);
            for (var step = StairStep; stair && step < run; step += StairStep)
                if (across) sheet.Line(MezzanineShapeKind.Access, x1 + step, y1, x1 + step, y2);
                else sheet.Line(MezzanineShapeKind.Access, x1, y1 + step, x2, y1 + step);
            sheet.Text(access.Name, PlanView, (x1 + x2) / 2, (y1 + y2) / 2, TextHeight);
        }

        // ------------------------------------------------------------------ the cut and the side of a line

        private static MezzanineView Section(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            const string view = SelectiveLateralBuilder.LateralView;
            var rack = assembly.Rack;
            var sheet = new Sheet(DetailOf(rack, key.Kind));
            var cell = key.Number - 1;
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                if (MezzanineRules.Has(rack, line, cell)) AddCut(sheet, assembly, line, cell, assembly.LineYs[line]);
                sheet.Text(rack.Lines[line].Name, view, assembly.LineYs[line] + assembly.DepthOf(line) / 2, -12, TextHeight);
            }

            for (var floor = 0; floor < rack.FloorCount; floor++) AddCutFloor(sheet, assembly, cell, floor);
            AddCutSeparators(sheet, assembly, cell);

            for (var line = 0; line < rack.Lines.Count; line++)
            {
                if (IsMeasured(rack, line)) sheet.Measure(DimensionDetail.Standard, view, assembly.LineYs[line], 0, BackOf(assembly, line), 0, -30);
                if (line > 0) sheet.Measure(DimensionDetail.Standard, view, BackOf(assembly, line - 1), 0, assembly.LineYs[line], 0, -30);
            }

            if (rack.Net)
                foreach (var x in new[] { -NetGap, assembly.Width + NetGap }) sheet.Line(MezzanineShapeKind.Net, x, 0, x, assembly.Height);

            sheet.Measure(DimensionDetail.Minimal, view, 0, 0, assembly.Width, 0, -sheet.Out(54, 30));
            var left = rack.Aisles[0].Floors[cell].Any(one => one) ? -NextFloorWidth : 0;
            var top = AddFloorHeights(sheet, assembly, view, left);
            sheet.Text(NameOf(rack) + ": " + Lower(CaptionOf(rack, key)), view, assembly.Width / 2, top + 24, TitleHeight);
            return sheet.View(rack, key, left - 130 - ElevationsShift(sheet, assembly), -78, assembly.Width + NextFloorWidth + 12, top + 42);
        }

        private static MezzanineView Lateral(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            const string view = SelectiveLateralBuilder.LateralView;
            var rack = assembly.Rack;
            var sheet = new Sheet(DetailOf(rack, key.Kind));
            var line = LineOf(rack, key.Number);
            var cell = FullestCell(rack, line);
            AddCut(sheet, assembly, line, cell, 0);
            foreach (var field in assembly.Panels.Where(field => !field.InAisle && field.Index == line && field.Cell == cell))
                AddPanels(sheet, assembly, view, field.Length, 0, new[] { (field.Start - assembly.LineYs[line], field.Top) });
            var depth = assembly.DepthOf(line);
            sheet.Measure(DimensionDetail.Minimal, view, 0, 0, depth, 0, -24);
            var top = AddFloorHeights(sheet, assembly, view, 0);
            var title = NameOf(rack) + ": " + Lower(CaptionOf(rack, key)) + ", celda " + SelectiveAnnotations.Num(cell + 1);
            sheet.Text(title, view, depth / 2, top + 24, TitleHeight);
            var half = title.Length * TitleHeight / 2;
            return sheet.View(rack, key, Math.Min(-130 - ElevationsShift(sheet, assembly), depth / 2 - half), -48, Math.Max(depth + 24, depth / 2 + half), top + 42);
        }

        /// <summary>The front the side of a line is drawn at: the first one with the most load levels.</summary>
        public static int FullestCell(MezzanineRack rack, int line) => Enumerable.Range(0, rack.CellCount).Where(cell => MezzanineRules.Has(rack, line, cell))
            .OrderByDescending(cell => MezzanineRules.TypeAt(rack, line, cell)?.Sections.Sum(section => section.Count) ?? 0).ThenBy(cell => cell).First();

        // What ties the posts that rise at either side of a cell in its cut: the celosía, where either one has it, or the diagonals.
        private static IReadOnlyList<MezzanineBrace> BracesOf(MezzanineRack rack, int line, int cell)
        {
            var braces = new[] { cell, cell + 1 }.Select(post => MezzanineRails.BraceAt(rack, line, post)).Where(brace => brace != MezzanineBrace.None).Distinct().OrderBy(brace => brace).ToList();
            return braces.Contains(MezzanineBrace.Celosia) ? new[] { MezzanineBrace.Celosia } : braces;
        }

        // One front of a line seen from its end: its cabecera at the left of the cell and its largueros. Over the last floor, the posts that rise at either side of it and
        // what ties them.
        private static void AddCut(Sheet sheet, MezzanineAssembly assembly, int line, int cell, double at)
        {
            var posts = assembly.Rack.Lines[line].Kind == MezzanineLineKind.Posts;
            var system = assembly.SystemOf(line, cell, cell, MezzanineParts.All);
            foreach (var rises in new[] { system.PostFrontExtensions, system.PostBackExtensions }) rises[0] = Math.Max(rises[0], rises[1]);
            var (rise, braces) = (assembly.Rack.Railing.Rise, BracesOf(assembly.Rack, line, cell));
            system.PostCabeceras[0] = assembly.CabeceraAt(line, cell, braces.FirstOrDefault());
            var cut = new SelectiveLateralBuilder().Cortes(system, assembly.Catalog)[0];
            var cabecera = new LateralHeaderLayoutBuilder().BuildForSystem(cut.Cabecera, LateralHeaderParametersFactory.FromConfiguration(cut.Cabecera), assembly.Catalog).Instances;
            var diagonals = braces.Select(brace => MezzanineFrames.DiagonalOf(cut.Cabecera, brace, rise, assembly.Catalog)).Where(diagonal => diagonal != null);
            foreach (var piece in cabecera.Concat(diagonals).Concat(cut.Largueros))
                if (!posts || IsFrontPost(piece)) sheet.Piece(Moved(piece, at, 0));
            AddShelves(sheet, assembly, line, cell, at, at + assembly.DepthOf(line));
            if (system.PostFrontExtensions[0] > 0 || system.PostBackExtensions[0] > 0) sheet.Railing = true;
        }

        private static void AddCutFloor(Sheet sheet, MezzanineAssembly assembly, int cell, int floor)
        {
            var rack = assembly.Rack;
            var top = assembly.DeckOf(floor);
            var beams = assembly.SurfaceOver(assembly.FloorY(floor));
            void Deck(MezzanineShapeKind kind, double x1, double x2) => sheet.Area(kind, x1, top, x2, top + MezzanineAssembly.DeckThickness);
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                if (MezzanineRules.HasFloorAcross(rack, line, cell, floor)) Deck(MezzanineShapeKind.Floor, assembly.LineYs[line], BackOf(assembly, line));
                if (!MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor)) continue;
                Deck(MezzanineShapeKind.Floor, assembly.LineYs[line], BackOf(assembly, line));
            }

            // The entrepaños of the cell are one behind the other: one of each line and each aisle is seen.
            foreach (var field in assembly.Panels.Where(field => field.Floor == floor && field.Cell == cell))
                AddPanels(sheet, assembly, SelectiveLateralBuilder.LateralView, field.Length, 0, new[] { (field.Start, field.Top) });

            for (var aisle = 0; aisle <= rack.Lines.Count; aisle++)
            {
                if (MezzanineRules.HasFloorOver(rack, aisle, cell, floor)) Deck(MezzanineShapeKind.Floor, BackOf(assembly, aisle - 1), assembly.LineYs[aisle]);
                if (!MezzanineRules.HasFloor(rack, aisle, cell, floor)) continue;
                if (aisle == 0) Deck(MezzanineShapeKind.NextFloor, -NextFloorWidth, 0);
                else if (aisle == rack.Lines.Count) Deck(MezzanineShapeKind.NextFloor, assembly.Width, assembly.Width + NextFloorWidth);
                else
                {
                    var (x1, x2) = (BackOf(assembly, aisle - 1), assembly.LineYs[aisle]);
                    Deck(MezzanineShapeKind.Floor, x1, x2);
                    if (rack.Aisles[aisle].Support == MezzanineAisleSupport.Beam) sheet.Area(MezzanineShapeKind.AisleBeam, assembly.FaceAt(aisle, cell, assembly.FloorY(floor)), beams - AisleBeamHeight, x2, beams);
                }
            }
        }

        // A cut has the separators between two lines it goes through: the ones to a line that starts at the side of the cell are in the cut of the next one.
        private static bool IsBetweenCuts(MezzanineRack rack, int aisle, int cell) => MezzanineRules.Has(rack, aisle - 1, cell) && MezzanineRules.Has(rack, aisle, cell);

        private static void AddCutSeparators(Sheet sheet, MezzanineAssembly assembly, int cell)
        {
            var rack = assembly.Rack;
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
            {
                if (!IsBetweenCuts(rack, aisle, cell)) continue;
                if (MezzanineRules.SeparatedPosts(rack, aisle).Contains(cell))
                    AddCutSeparators(sheet, assembly, MezzanineSeparator.Formed, aisle, new[] { cell }, assembly.SeparatorLevels(aisle, cell));

                // The railing of the ends of the aisles at either side of the cell.
                for (var floor = 0; floor < rack.FloorCount; floor++)
                    AddCutSeparators(sheet, assembly, rack.Railing.Separator, aisle, CutPosts(rack, aisle, floor, cell), assembly.RailSeparatorYs(floor));
            }
        }

        // The posts of a cell, of the two it has, where the end of an aisle has its railing.
        private static IReadOnlyList<int> CutPosts(MezzanineRack rack, int aisle, int floor, int cell) => MezzanineRails.AislePosts(rack, aisle, floor).Where(post => post == cell || post == cell + 1).ToList();

        // The ones of two posts are one behind the other, so they are drawn once unless they start at another place.
        private static void AddCutSeparators(Sheet sheet, MezzanineAssembly assembly, MezzanineSeparator separator, int aisle, IReadOnlyList<int> posts, IReadOnlyList<double> levels)
        {
            const string view = DynamicRackDefaults.SeparatorView;
            var catalog = assembly.Catalog;
            var id = MezzanineCatalog.IdOf(separator);
            var block = catalog.Blocks.FindBlock(id, view)?.BlockName;
            if (string.IsNullOrWhiteSpace(block)) return;
            var mate = CatalogLookup.Local(catalog, id, DynamicRackDefaults.SeparatorMatePoint, view);
            foreach (var y in levels)
                foreach (var (start, length) in posts.Select(post => assembly.SeparatorAcross(separator, aisle, post, y)).Distinct())
                    sheet.Piece(separator == MezzanineSeparator.Structural ? Structural(id, block, view, new Point2D(start, y), length)
                        : SelectiveSeparadorPlacement.Separador(block, view, new Point2D(start, y), mate, length));
        }

        // ------------------------------------------------------------------ the front of a line

        private static MezzanineView Front(MezzanineAssembly assembly, MezzanineViewKey key)
        {
            const string view = SelectiveRackDefaults.View;
            var rack = assembly.Rack;
            var sheet = new Sheet(DetailOf(rack, key.Kind));
            var line = LineOf(rack, key.Number);
            var back = key.Kind == MezzanineViewKind.FrontDown;
            foreach (var (first, last) in MezzanineRules.RunsOf(rack, line))
            {
                var system = assembly.SystemOf(line, first, last, MezzanineParts.All);
                system.ViewBackFace = back;
                (back ? system.PostFrontExtensions : system.PostBackExtensions).Clear(); // only the railing of the face that is seen
                foreach (var piece in new SelectiveFrontalBuilder().Build(system, assembly.Catalog)) sheet.Piece(Moved(piece, assembly.PostXs[first], 0));
            }

            var (from, to) = SpanOf(rack, line);
            var (left, right) = (assembly.PostXs[from] - rack.PostPeralte / 2, assembly.PostXs[to + 1] + rack.PostPeralte / 2);
            sheet.Railing = Enumerable.Range(from, to - from + 2).Any(post => MezzanineRules.HasRailing(rack, line, post, back ? MezzanineFace.Down : MezzanineFace.Up));
            // The entrepaños that rest on the larguero of the face that is seen, from either of its sides: seen from their end.
            var face = new MezzaninePanelSupport(line, back ? MezzanineFace.Down : MezzanineFace.Up);
            foreach (var floor in assembly.Panels.Where(field => field.RestsOn(face)).GroupBy(field => field.Floor))
                AddPanels(sheet, assembly, view, 0, 0, floor.SelectMany(field => field.Along.Select(x => (x, MezzaninePanels.FrontTop(assembly, face, field.Cell, field.Floor)))));
            for (var cell = from; cell <= to; cell++)
            {
                sheet.Text(SelectiveAnnotations.Num(cell + 1), view, (assembly.PostXs[cell] + assembly.PostXs[cell + 1]) / 2, -12, TextHeight);
                sheet.Measure(DimensionDetail.Standard, view, assembly.PostXs[cell], 0, assembly.PostXs[cell + 1], 0, -30);
                AddShelves(sheet, assembly, line, cell, assembly.PostXs[cell] + rack.PostPeralte / 2, assembly.PostXs[cell + 1] - rack.PostPeralte / 2);
            }

            sheet.Measure(DimensionDetail.Minimal, view, left, 0, right, 0, -sheet.Out(54, 30));
            var top = AddFloorHeights(sheet, assembly, view, left);
            sheet.Text(NameOf(rack) + ": " + Lower(CaptionOf(rack, key)), view, (left + right) / 2, top + 24, TitleHeight);
            return sheet.View(rack, key, left - 130 - ElevationsShift(sheet, assembly), -78, right + 24, top + 42);
        }

        // The name and the height of each floor at the left of an elevation, and the whole height; it gives back the top of the drawing. In «Detallado», each floor
        // from the second has its elevation from the ground too, a column each, further out than the whole height: the one of the first is the first link of the chain.
        private static double AddFloorHeights(Sheet sheet, MezzanineAssembly assembly, string view, double left)
        {
            var below = 0.0;
            var shift = ElevationsShift(sheet, assembly);
            for (var floor = 0; floor < assembly.Rack.FloorCount; floor++)
            {
                var y = assembly.FloorY(floor);
                sheet.Measure(DimensionDetail.Standard, view, left, below, left, y, -30);
                sheet.Text("Piso " + SelectiveAnnotations.Num(floor + 1), view, left - 78 - shift, y, TextHeight);
                if (floor > 0) sheet.Measure(DimensionDetail.Detailed, view, left, 0, left, y, -(54 + ElevationStep * floor));
                below = y;
            }

            var top = assembly.Tallest + (sheet.Railing ? assembly.Rack.Railing.Rise : 0);
            sheet.Measure(DimensionDetail.Minimal, view, left, 0, left, assembly.Height, -sheet.Out(54, 30));
            return top;
        }

        // How much further out the names of the floors go: as far as the columns of the elevations.
        private static double ElevationsShift(Sheet sheet, MezzanineAssembly assembly) =>
            sheet.Detail == DimensionDetail.Detailed ? ElevationStep * Math.Max(0, assembly.Rack.FloorCount - 1) : 0;

        // ------------------------------------------------------------------ the pieces of a view

        private static string NameOf(MezzanineRack rack) => string.IsNullOrWhiteSpace(rack.Name) ? "Mezzanine" : rack.Name.Trim();

        private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);

        private static double BackOf(MezzanineAssembly assembly, int line) => assembly.LineYs[line] + assembly.DepthOf(line);

        private static (int First, int Last) SpanOf(MezzanineRack rack, int line)
        {
            var runs = MezzanineRules.RunsOf(rack, line);
            return (runs[0].First, runs[runs.Count - 1].Last);
        }

        // Of a cabecera and its largueros, what a single post has: the front post with its plate, its reinforcement and its railing, and the front larguero.
        private static bool IsFrontPost(HeaderBlockInstance piece) =>
            !piece.MirroredX && (piece.Role == HeaderBlockRole.Post || piece.Role == HeaderBlockRole.BasePlate || piece.Role == HeaderBlockRole.Beam);

        private static HeaderBlockInstance Moved(HeaderBlockInstance piece, double dx, double dy) =>
            Copy(piece, piece.RotationRadians, point => new Point2D(point.X + dx, point.Y + dy));

        // From the plan of a Selectivo (depth along X, fronts along Y) to the one of the mezzanine: a quarter turn to the right.
        private static HeaderBlockInstance Turned(HeaderBlockInstance piece, double depth, double along) =>
            Copy(piece, piece.RotationRadians - Math.PI / 2, point => new Point2D(along + point.Y, -(depth + point.X)));

        private static HeaderBlockInstance Copy(HeaderBlockInstance source, double rotation, Func<Point2D, Point2D> place)
        {
            var copy = new HeaderBlockInstance
            {
                Role = source.Role,
                PieceId = source.PieceId,
                BlockName = source.BlockName,
                View = source.View,
                Insertion = place(source.Insertion),
                ConnectionAnchor = place(source.ConnectionAnchor),
                RotationRadians = rotation,
                MirroredX = source.MirroredX,
                MirroredY = source.MirroredY,
                Text = source.Text,
                TextHeight = source.TextHeight,
                DimensionOffset = source.DimensionOffset,
                DimensionStyleName = source.DimensionStyleName,
            };
            foreach (var pair in source.DynamicParameters) copy.DynamicParameters[pair.Key] = pair.Value;
            return copy;
        }

        // What a view gathers while it is built.
        private sealed class Sheet
        {
            private readonly List<HeaderBlockInstance> pieces = new List<HeaderBlockInstance>();
            private readonly List<MezzanineShape> shapes = new List<MezzanineShape>();
            private readonly List<(IReadOnlyList<HeaderBlockInstance> Pieces, List<HeaderPlacement> Places)> groups = new();
            private readonly Dictionary<string, int> known = new Dictionary<string, int>(StringComparer.Ordinal);

            /// <param name="detail">How many dimensions the view draws (I-91).</param>
            public Sheet(DimensionDetail detail) => Detail = detail;

            /// <summary>I-91: how many dimensions the view draws; a dimension of a higher level is not drawn.</summary>
            public DimensionDetail Detail { get; }

            public double MinX { get; private set; }

            public double MinY { get; private set; }

            public double MaxX { get; private set; }

            public double MaxY { get; private set; }

            /// <summary>Whether a post was placed above a cabecera: the drawing is taller than its cabeceras.</summary>
            public bool Railing { get; set; }

            public void Piece(HeaderBlockInstance piece) => pieces.Add(piece);

            public void Text(string text, string view, double x, double y, double height) => pieces.Add(SelectiveAnnotations.Label(text, view, new Point2D(x, y), height));

            /// <summary>I-91: where a whole measure goes: out of the chain of «Estándar», or in its place in «Mínimo», which has no chain.</summary>
            public double Out(double standard, double minimal) => Detail == DimensionDetail.Minimal ? minimal : standard;

            /// <param name="least">The least level that draws it.</param>
            public void Measure(DimensionDetail least, string view, double x1, double y1, double x2, double y2, double offset)
            {
                if (Detail < least || least == DimensionDetail.None || Math.Abs(x2 - x1) + Math.Abs(y2 - y1) < 1e-6) return;
                pieces.Add(new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Dimension,
                    View = view,
                    Insertion = new Point2D(x1, y1),
                    ConnectionAnchor = new Point2D(x2, y2),
                    DimensionOffset = offset,
                    TextHeight = TextHeight,
                });
            }

            public void Area(MezzanineShapeKind kind, double x1, double y1, double x2, double y2) => Add(new MezzanineShape(kind, x1, y1, x2, y2, true));

            public void Line(MezzanineShapeKind kind, double x1, double y1, double x2, double y2) => Add(new MezzanineShape(kind, x1, y1, x2, y2, false));

            private void Add(MezzanineShape shape)
            {
                shapes.Add(shape);
                Reach(shape.X1, shape.Y1);
                Reach(shape.X2, shape.Y2);
            }

            /// <summary>What is measured around the view leaves room up to there.</summary>
            public void Reach(double x, double y)
            {
                MinX = Math.Min(MinX, x);
                MinY = Math.Min(MinY, y);
                MaxX = Math.Max(MaxX, x);
                MaxY = Math.Max(MaxY, y);
            }

            // The cabeceras of different lines that are equal are one block placed in all of them.
            public void Group(IReadOnlyList<HeaderBlockInstance> group, IEnumerable<(double X, double Y)> places)
            {
                if (group.Count == 0) return;
                var signature = string.Join("|", group.Select(SignatureOf));
                if (!known.TryGetValue(signature, out var index))
                {
                    known[signature] = index = groups.Count;
                    groups.Add((group, new List<HeaderPlacement>()));
                }

                groups[index].Places.AddRange(places.Select(place => new HeaderPlacement(place.X, false, place.Y)));
            }

            public MezzanineView View(MezzanineRack rack, MezzanineViewKey key, double minX, double minY, double maxX, double maxY)
            {
                var plan = HeaderInstanceGrouper.Group(pieces, GroupPrefix);
                var headers = groups.Select((group, index) => new HeaderGroup(GroupPrefix + "_CABECERA_" + index.ToString(CultureInfo.InvariantCulture), group.Pieces, group.Places));
                return new MezzanineView(key, CaptionOf(rack, key), SuffixOf(key), new HeaderRunPlan(headers.Concat(plan.Headers).ToList(), plan.LooseInstances), shapes, minX, minY, maxX, maxY);
            }

            private static string SignatureOf(HeaderBlockInstance piece) => string.Join(";", new[]
            {
                ((int)piece.Role).ToString(CultureInfo.InvariantCulture), piece.BlockName, piece.PieceId, piece.MirroredX ? "1" : "0", piece.MirroredY ? "1" : "0",
                Number(piece.RotationRadians), Number(piece.Insertion.X), Number(piece.Insertion.Y), Number(piece.ConnectionAnchor.X), Number(piece.ConnectionAnchor.Y),
            }.Concat(piece.DynamicParameters.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + Number(pair.Value))));

            private static string Number(double value) => Math.Round(value, 6).ToString(CultureInfo.InvariantCulture);
        }
    }
}
