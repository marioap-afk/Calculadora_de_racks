using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// The measures the catalog gives a mezzanine: the height of the first troquel and the pitch of the post, how far above its troquel a larguero
    /// carries, and what two posts add to the length of the larguero between them.
    /// </summary>
    public sealed record MezzanineGrid(double Base, double Pitch, double BeamRise, double PostGap)
    {
        public static MezzanineGrid Of(MezzanineRack rack, RackCatalog catalog)
        {
            var postId = rack?.Frames.Concat(rack.Posts).Select(frame => frame.PostId).FirstOrDefault(id => !string.IsNullOrWhiteSpace(id)) ?? catalog?.Defaults?.Post;
            var hole = catalog?.ConnectionLayout.FindConnectionLayout(postId, SelectiveRackDefaults.PostBeamPoint, SelectiveRackDefaults.View);
            var start = catalog?.ConnectionLayout.FindConnectionLayout(MezzanineCatalog.StepBeamId, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View);
            var peralte = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = rack?.PostPeralte ?? 0.0 };
            var separator = catalog?.ConnectionLayout.FindConnectionLayout(postId, DynamicRackDefaults.SeparatorPostPoint, SelectiveLateralBuilder.LateralView);
            var gap = 2.0 * (SelectivePostGeometry.Resolve(hole, peralte).X + SelectivePostGeometry.Resolve(start, peralte).X);
            return new MezzanineGrid(hole?.LocalY ?? SelectiveRackDefaults.TroquelPaso, SelectiveRackDefaults.TroquelPaso, start?.LocalY ?? 0.0, gap)
            {
                SeparatorBase = separator?.LocalY ?? SelectiveRackDefaults.TroquelPaso,
                TubeRise = catalog?.ConnectionLayout.FindConnectionLayout(MezzanineCatalog.TubeBeamId, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View)?.LocalY ?? 0.0,
                PanelThickness = MezzaninePanels.ThicknessOf(catalog),
            };
        }

        /// <summary>The height of the first hole of the post a separator takes; its pitch is <see cref="Pitch"/> too.</summary>
        public double SeparatorBase { get; init; }

        /// <summary>How far over its hole the upper edge of the tube is; of every other larguero, <see cref="BeamRise"/>.</summary>
        public double TubeRise { get; init; }

        /// <summary>How thick the sheet of the entrepaños is: the cover of a floor rests on them, that much over the top of the largueros.</summary>
        public double PanelThickness { get; init; }

        /// <summary>How far over the hole of the larguero of a floor its cover starts: on the entrepaños that rest on the larguero.</summary>
        public double DeckRise => BeamRise + PanelThickness;

        /// <summary>The troquel closest to a height.</summary>
        public double Nearest(double height) => Base + Math.Max(0.0, Math.Round((height - Base) / Pitch, MidpointRounding.AwayFromZero)) * Pitch;

        /// <summary>A separation, taken up to the pitch.</summary>
        public double Step(double separation) => Math.Max(Pitch, Math.Ceiling(separation / Pitch - 1e-9) * Pitch);
    }

    /// <summary>One row of the stack of a front, from the ground up: a load level, or a floor. A front that is put together also has the rails of its railing, over the floor of their section.</summary>
    public sealed record MezzanineStackRow(bool IsFloor, int Section, int Index, double Y, double Clear, bool Fits)
    {
        public bool IsRail { get; init; }
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the rules of a modular mezzanine, the only place that answers them; the drawing, the BOM and the page read them
    /// from here. Lines, cells and floors are counted from 0. An aisle goes before the line of its number; the last one, after the last line.
    /// </summary>
    public static class MezzanineRules
    {
        public const int MaxCells = 60;
        public const int MaxLines = 80;
        public const int MaxFloors = 8;

        /// <summary>The most fondos the page gives a rack.</summary>
        public const int MaxFondos = 10;

        /// <summary>The highest identity of a line that is read: far more than the lines a mezzanine gets in its life.</summary>
        public const int MaxLineId = 1000000;

        /// <summary>The depth of a post, and the one of its reinforcement behind it.</summary>
        public const double PostDepth = 3.0;

        /// <summary>The first level over the ground and over a floor, when nobody has said another.</summary>
        public const double FirstSeparation = 4.0;
        public const double SeparationOverFloor = 8.0;

        /// <summary>The least that can be asked between two cargadores, so a front never has hundreds of them.</summary>
        public const double MinJoistDistance = 4.0;

        /// <summary>What must be left between the larguero of a floor and the last level under it, besides its peralte.</summary>
        private const double RoomUnderFloor = 2.0;

        /// <summary>How thick the cover of a floor is.</summary>
        public const double DeckThickness = 1.5;

        // ------------------------------------------------------------------ what is where

        public static bool IsEdge(MezzanineRack rack, int aisle) => aisle == 0 || aisle == rack.Lines.Count;

        /// <summary>Whether the line has a front in the cell.</summary>
        public static bool Has(MezzanineRack rack, int line, int cell) =>
            line >= 0 && line < rack.Lines.Count && cell >= 0 && cell < rack.CellCount && rack.Lines[line].Cells[cell] != null;

        /// <summary>Whether the line has a post there: a front at one of its sides. Post p is at the left of cell p.</summary>
        public static bool HasPost(MezzanineRack rack, int line, int post) => Has(rack, line, post - 1) || Has(rack, line, post);

        public static MezzanineFrontType TypeOf(MezzanineRack rack, string id) =>
            id == null ? null : rack.Types.FirstOrDefault(type => string.Equals(type.Id, id, StringComparison.Ordinal));

        /// <summary>The type of the front of a rack; null in a line of posts and where there is no front.</summary>
        public static MezzanineFrontType TypeAt(MezzanineRack rack, int line, int cell) =>
            Has(rack, line, cell) && rack.Lines[line].Kind == MezzanineLineKind.Rack ? TypeOf(rack, rack.Lines[line].Cells[cell]) : null;

        /// <summary>
        /// Whether the aisle has floor in the cell at that height. It needs a line that holds it at one of its sides at least; separators have none. At
        /// an edge it says whether the edge gives to another structure with floor.
        /// </summary>
        public static bool HasFloor(MezzanineRack rack, int aisle, int cell, int floor)
        {
            if (aisle < 0 || aisle >= rack.Aisles.Count || cell < 0 || cell >= rack.CellCount || floor < 0 || floor >= rack.FloorCount) return false;
            var one = rack.Aisles[aisle];
            return (one.Use == MezzanineAisleUse.Aisle || IsEdge(rack, aisle)) && one.Floors[cell][floor] && (Has(rack, aisle - 1, cell) || Has(rack, aisle, cell));
        }

        /// <summary>
        /// Whether the floor goes on over the separators of two racks back to back: where both have floor inside. It rests on the largueros of the two faces that look at
        /// each other, with no cargadores.
        /// </summary>
        public static bool HasFloorOver(MezzanineRack rack, int aisle, int cell, int floor) =>
            !IsEdge(rack, aisle) && rack.Aisles[aisle].Use == MezzanineAisleUse.Separator && HasInside(TypeAt(rack, aisle - 1, cell), floor) && HasInside(TypeAt(rack, aisle, cell), floor);

        /// <summary>Whether the floor goes on over a line of posts: where the aisles at both its sides have it. Its two halves meet on the larguero of the line.</summary>
        public static bool HasFloorAcross(MezzanineRack rack, int line, int cell, int floor) =>
            rack.Lines[line].Kind == MezzanineLineKind.Posts && HasFloor(rack, line, cell, floor) && HasFloor(rack, line + 1, cell, floor);

        /// <summary>Whether a type has floor inside at the height of a floor: what it says, or the rule: no load levels right above.</summary>
        public static bool HasInside(MezzanineFrontType type, int floor) => type != null && type.Inside[floor] switch
        {
            MezzanineInside.Yes => true,
            MezzanineInside.No => false,
            _ => AutomaticInside(type, floor),
        };

        public static bool AutomaticInside(MezzanineFrontType type, int floor) => type.Sections[floor + 1].Count == 0;

        // ------------------------------------------------------------------ the larguero of a floor

        /// <summary>The faces whose larguero a line chooses: both of a rack, the only one of a line of posts.</summary>
        public static IReadOnlyList<MezzanineFace> FacesOf(MezzanineLineKind kind) =>
            kind == MezzanineLineKind.Posts ? new[] { MezzanineFace.Up } : new[] { MezzanineFace.Up, MezzanineFace.Down };

        /// <summary>
        /// The larguero the rule gives a face of a front at a floor (contract §3.1): with an angle between two floors, inverted for the floor of the aisle
        /// alone, a step for the floor inside alone and none where there is no floor. A line of posts has one: with an angle between two floors, a
        /// step with one, turned (inverted) when that floor is the one before the line, so its step looks at it and holds its entrepaños.
        /// </summary>
        public static MezzanineBeam AutomaticBeam(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (!Has(rack, line, cell)) return MezzanineBeam.None;
            if (rack.Lines[line].Kind == MezzanineLineKind.Posts)
            {
                // Its larguero hangs at the side of the line before, with its step toward the next one: with floor before it alone, the step is turned.
                var before = HasFloor(rack, line, cell, floor);
                var after = HasFloor(rack, line + 1, cell, floor);
                return before && after ? MezzanineBeam.WithAngle : after ? MezzanineBeam.Step : before ? MezzanineBeam.Inverted : MezzanineBeam.None;
            }

            var outside = HasFloor(rack, face == MezzanineFace.Up ? line : line + 1, cell, floor);
            var inside = HasInside(TypeAt(rack, line, cell), floor);
            return outside && inside ? MezzanineBeam.WithAngle : outside ? MezzanineBeam.Inverted : inside ? MezzanineBeam.Step : MezzanineBeam.None;
        }

        /// <summary>The larguero chosen by hand; null when the rule rules.</summary>
        public static MezzanineBeam? ChosenBeam(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (rack.Overrides.Count == 0 || line < 0 || line >= rack.Lines.Count) return null;
            var id = rack.Lines[line].Id;
            foreach (var one in rack.Overrides)
                if (one.Cell == cell && one.Floor == floor && one.Face == face && one.LineId == id) return one.Beam;
            return null;
        }

        /// <summary>The larguero a face has at a floor: the chosen one, or the one of the rule.</summary>
        public static MezzanineBeam BeamAt(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face) =>
            !Has(rack, line, cell) ? MezzanineBeam.None : ChosenBeam(rack, line, cell, floor, face) ?? AutomaticBeam(rack, line, cell, floor, face);

        // ------------------------------------------------------------------ heights

        /// <summary>The height of the larguero of a floor: the troquel closest to the one typed.</summary>
        public static double FloorY(MezzanineRack rack, MezzanineGrid grid, int floor) => grid.Nearest(rack.Floors[floor].Height);

        /// <summary>The height of what is walked on at a floor: its cover, over the entrepaños its larguero carries.</summary>
        public static double WalkedY(MezzanineRack rack, MezzanineGrid grid, int floor) => FloorY(rack, grid, floor) + grid.DeckRise + DeckThickness;

        /// <summary>The levels and the floors of a type, from the ground up, each at its troquel.</summary>
        public static IReadOnlyList<MezzanineStackRow> StackOf(MezzanineRack rack, MezzanineGrid grid, MezzanineFrontType type)
        {
            var rows = new List<MezzanineStackRow>();
            var below = 0.0;
            var first = true; // the first larguero is measured from the first troquel: the ground is not one
            for (var section = 0; section <= rack.FloorCount; section++)
            {
                var levels = type?.Sections[section] ?? Array.Empty<MezzanineLevel>();
                for (var i = 0; i < levels.Count; i++)
                {
                    var y = (first ? grid.Base : below) + grid.Step(levels[i].Separation);
                    rows.Add(new MezzanineStackRow(false, section, i, y, y - below, true));
                    below = y;
                    first = false;
                }

                if (section == rack.FloorCount) break;
                var floorY = FloorY(rack, grid, section);
                var clear = floorY - below;
                rows.Add(new MezzanineStackRow(true, section, -1, floorY, clear, levels.Count == 0 || clear >= rack.Floors[section].BeamPeralte + RoomUnderFloor));
                below = floorY;
                first = false;
            }

            return rows;
        }

        /// <summary>How high the cabeceras of automatic height are, all the same: up to what the highest larguero carries, in whole steps of the post.</summary>
        public static double AutomaticHeight(MezzanineRack rack, MezzanineGrid grid) =>
            HeightFor(grid, UsedTypes(rack).Select(type => TopOf(rack, grid, type)).Append(TopOf(rack, grid, null)).Max());

        /// <summary>How high a cabecera must be at least: up to the last floor and to the levels of the fronts at the sides of the posts that use it; 0 when none does.</summary>
        public static double LeastHeight(MezzanineRack rack, MezzanineGrid grid, MezzanineFrame frame)
        {
            var tops = rack.Types.ToDictionary(type => type.Id, type => TopOf(rack, grid, type), StringComparer.Ordinal);
            var floors = TopOf(rack, grid, null);
            double At(int line, int cell) => TypeAt(rack, line, cell) is MezzanineFrontType type ? tops[type.Id] : floors;
            var top = double.NegativeInfinity;
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    if (HasPost(rack, line, post) && ReferenceEquals(FrameAt(rack, line, post), frame)) top = Math.Max(top, Math.Max(At(line, post - 1), At(line, post)));
            return double.IsNegativeInfinity(top) ? 0.0 : HeightFor(grid, top);
        }

        // The highest larguero of a front of that type; of a front without one (a line of posts), the highest floor.
        private static double TopOf(MezzanineRack rack, MezzanineGrid grid, MezzanineFrontType type) => StackOf(rack, grid, type).Max(row => row.Y);

        private static double HeightFor(MezzanineGrid grid, double top) => Math.Ceiling((top + grid.BeamRise) / grid.Pitch - 1e-9) * grid.Pitch;

        private static IEnumerable<MezzanineFrontType> UsedTypes(MezzanineRack rack)
        {
            var ids = new HashSet<string>(rack.Lines.Where(line => line.Kind == MezzanineLineKind.Rack).SelectMany(line => line.Cells).Where(id => id != null), StringComparer.Ordinal);
            return rack.Types.Where(type => ids.Contains(type.Id));
        }

        // ------------------------------------------------------------------ cabeceras and posts

        public static IReadOnlyList<MezzanineFrame> FramesFor(MezzanineRack rack, MezzanineLineKind kind) => kind == MezzanineLineKind.Posts ? rack.Posts : rack.Frames;

        /// <summary>The cabecera (or the single post) a line has at a post, counted from 0.</summary>
        public static MezzanineFrame FrameAt(MezzanineRack rack, int line, int post)
        {
            var one = rack.Lines[line];
            var id = one.OtherPosts.Contains(post + 1) ? one.OtherFrameId : one.FrameId;
            var list = FramesFor(rack, one.Kind);
            return list.FirstOrDefault(frame => string.Equals(frame.Id, id, StringComparison.Ordinal)) ?? list.FirstOrDefault();
        }

        public static double HeightOf(MezzanineFrame frame, double automatic) => frame == null || frame.AutoHeight ? automatic : frame.Height;

        /// <summary>How high the reinforcement of a post goes; 0 for none.</summary>
        public static double ReinforcementOf(MezzanineFrame frame, double height) =>
            frame == null ? 0.0 : frame.WholeReinforcement ? height : Math.Min(Math.Max(0.0, frame.Reinforcement), height);

        /// <summary>How high the reinforcement goes in the single post a line has at a post; 0 for none, and in a rack, whose reinforcements are between its own two posts.</summary>
        public static double SingleReinforcementAt(MezzanineRack rack, int line, int post, double automatic) =>
            rack.Lines[line].Kind == MezzanineLineKind.Posts && FrameAt(rack, line, post) is MezzanineFrame frame ? ReinforcementOf(frame, HeightOf(frame, automatic)) : 0.0;

        /// <summary>How deep a line is: its cabeceras or, in a line of single posts, the post with its reinforcement, where any of them has one.</summary>
        public static double DepthOf(MezzanineRack rack, int line) => rack.Lines[line].Kind == MezzanineLineKind.Rack ? rack.Lines[line].Depth
            : Enumerable.Range(0, rack.CellCount + 1).Any(post => HasPost(rack, line, post) && SingleReinforcementAt(rack, line, post, double.PositiveInfinity) > 0.0) ? 2 * PostDepth : PostDepth;

        /// <summary>The cargadores that hold a floor in a front whose posts are so far apart.</summary>
        public static int JoistsIn(MezzanineJoists joists, double pitch) => joists.ByDistance ? (int)Math.Ceiling(pitch / joists.Distance - 1e-9) : joists.PerCell;

        /// <summary>How many posts of the mezzanine use a cabecera or a single post.</summary>
        public static int UsesOf(MezzanineRack rack, MezzanineFrame frame)
        {
            var count = 0;
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    if (HasPost(rack, line, post) && ReferenceEquals(FrameAt(rack, line, post), frame)) count++;
            return count;
        }

        /// <summary>How many fronts use a type.</summary>
        public static int UsesOf(MezzanineRack rack, MezzanineFrontType type) =>
            rack.Lines.Where(line => line.Kind == MezzanineLineKind.Rack).Sum(line => line.Cells.Count(id => string.Equals(id, type.Id, StringComparison.Ordinal)));

        // ------------------------------------------------------------------ the railing

        /// <summary>
        /// Whether the post of a face rises as railing (in a line of posts, its only one, asked at <see cref="MezzanineFace.Up"/>). At an end of the
        /// line the whole cabecera rises, where the line says so and it has neither a wall nor another mezzanine behind; on the long faces, the post of the face with no floor in front of the last floor, on
        /// either of its fronts, unless that front has a wall or another mezzanine there. Only where someone walks: at a front with the last floor, inside it or at one of its sides. The rack at the
        /// other side of a separator goes on from this one, with its floor or its load levels, so nothing rises between them. A post that carries rails over the last floor rises too
        /// (<see cref="MezzanineRails"/>).
        /// </summary>
        public static bool HasRailing(MezzanineRack rack, int line, int post, MezzanineFace face)
        {
            if (rack.Railing.Rise <= 0.0 || rack.FloorCount == 0 || !HasPost(rack, line, post)) return false;
            var one = rack.Lines[line];
            var isPost = one.Kind == MezzanineLineKind.Posts;
            if (isPost && face == MezzanineFace.Down) return false;
            var top = rack.FloorCount - 1;
            if ((IsWalked(post) && MezzanineRails.IsEndClosed(rack, line, post, MezzanineSide.Left)) || (IsWalked(post - 1) && MezzanineRails.IsEndClosed(rack, line, post, MezzanineSide.Right))) return true;
            if (MezzanineRails.NeedsPost(rack, line, post, face)) return true;
            if (!rack.Railing.LongFaces) return false;

            for (var cell = post - 1; cell <= post; cell++)
            {
                if (!Has(rack, line, cell) || !IsWalked(cell) || MezzanineRails.IsWalled(rack, line, cell, face)) continue;
                var (before, after) = MezzanineRails.SomethingBeside(rack, line, cell, top);
                if (isPost ? !before || !after : face == MezzanineFace.Up ? !before : !after) return true;
            }

            return false;

            bool IsWalked(int cell) => HasFloor(rack, line, cell, top) || HasFloor(rack, line + 1, cell, top) || HasInside(TypeAt(rack, line, cell), top);
        }

        // ------------------------------------------------------------------ between the lines

        /// <summary>The fondos of the rack a line is of: the lines of racks joined one to the next with separators. A line of posts is alone.</summary>
        public static (int First, int Last) RackOf(MezzanineRack rack, int line)
        {
            bool IsJoined(int aisle) => !IsEdge(rack, aisle) && rack.Aisles[aisle].Use == MezzanineAisleUse.Separator
                && rack.Lines[aisle - 1].Kind == MezzanineLineKind.Rack && rack.Lines[aisle].Kind == MezzanineLineKind.Rack;
            var (first, last) = (line, line);
            while (IsJoined(first)) first--;
            while (IsJoined(last + 1)) last++;
            return (first, last);
        }

        /// <summary>The posts of two racks back to back that a separator joins: the ones both lines have.</summary>
        public static IReadOnlyList<int> SeparatedPosts(MezzanineRack rack, int aisle) =>
            IsEdge(rack, aisle) || rack.Aisles[aisle].Use != MezzanineAisleUse.Separator
                ? Array.Empty<int>()
                : Enumerable.Range(0, rack.CellCount + 1).Where(post => HasPost(rack, aisle - 1, post) && HasPost(rack, aisle, post)).ToList();

        /// <summary>The posts with a beam across the aisle at a floor: the ones at the sides of its cells with floor, when it rests on beams.</summary>
        public static IReadOnlyList<int> AisleBeamPosts(MezzanineRack rack, int aisle, int floor) =>
            IsEdge(rack, aisle) || rack.Aisles[aisle].Support != MezzanineAisleSupport.Beam
                ? Array.Empty<int>()
                : Enumerable.Range(0, rack.CellCount + 1).Where(post => HasFloor(rack, aisle, post - 1, floor) || HasFloor(rack, aisle, post, floor)).ToList();

        // ------------------------------------------------------------------ what is wrong

        /// <summary>What must be corrected before the mezzanine is drawn; none when it can be.</summary>
        public static IReadOnlyList<string> ErrorsOf(MezzanineRack rack, RackCatalog catalog)
        {
            if (rack == null) return new[] { "No hay un mezzanine descrito." };
            var structure = StructureProblem(rack);
            if (structure != null) return new[] { structure };

            var errors = new List<string>();
            var grid = MezzanineGrid.Of(rack, catalog);
            for (var floor = 1; floor < rack.FloorCount; floor++)
                if (FloorY(rack, grid, floor) <= FloorY(rack, grid, floor - 1))
                    errors.Add("El Piso " + (floor + 1) + " no está más arriba que el Piso " + floor + ".");
            foreach (var type in UsedTypes(rack))
                foreach (var row in StackOf(rack, grid, type))
                    if (row.IsFloor && !row.Fits && (row.Section == 0 || row.Y > FloorY(rack, grid, row.Section - 1))) // a floor that is not above is said already
                        errors.Add("«" + type.Name + "»: los niveles no caben debajo del Piso " + (row.Section + 1) + ". Quedan " + MezzanineNumbers.Plain(row.Clear)
                            + " in y hacen falta al menos " + MezzanineNumbers.Plain(rack.Floors[row.Section].BeamPeralte + RoomUnderFloor) + ".");
            foreach (var frame in rack.Frames.Concat(rack.Posts))
                if (!frame.AutoHeight && LeastHeight(rack, grid, frame) is var least && frame.Height < least)
                    errors.Add("«" + frame.Name + "» mide " + MezzanineNumbers.Plain(frame.Height) + " in y los largueros que lleva piden " + MezzanineNumbers.Plain(least) + " in.");
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
                if (rack.Aisles[aisle].Width <= 0.0)
                    errors.Add((rack.Aisles[aisle].Use == MezzanineAisleUse.Separator ? "Al separador entre " : "Al pasillo entre ") + rack.Lines[aisle - 1].Name + " y " + rack.Lines[aisle].Name + " le falta su ancho.");
            foreach (var access in rack.Accesses.Where(one => one.InAisle && rack.Aisles[one.At].Use == MezzanineAisleUse.Separator))
                errors.Add("«" + access.Name + "» está entre " + rack.Lines[access.At - 1].Name + " y " + rack.Lines[access.At].Name + ", que van unidas con separadores: ahí no hay pasillo. Elige otro lugar en «Junto a».");
            if (!rack.Lines.Any(line => line.Cells.Any(cell => cell != null))) errors.Add("Ninguna línea tiene frentes.");
            if (errors.Count == 0) errors.AddRange(MezzanineRails.ErrorsOf(new MezzanineAssembly(rack, catalog))); // over floors and cabeceras that are right
            return errors;
        }

        /// <summary>What can be drawn but should be looked at, with what the entrepaños of its floors ask (<see cref="MezzaninePanels.NoticesOf"/>).</summary>
        public static IReadOnlyList<string> NoticesOf(MezzanineRack rack, RackCatalog catalog)
        {
            var notices = NoticesOf(rack).ToList();
            if (catalog != null && rack != null && StructureProblem(rack) == null) notices.AddRange(MezzaninePanels.NoticesOf(new MezzanineAssembly(rack, catalog)));
            return notices;
        }

        /// <summary>What can be drawn but should be looked at.</summary>
        public static IReadOnlyList<string> NoticesOf(MezzanineRack rack)
        {
            var notices = new List<string>();
            if (rack == null || StructureProblem(rack) != null) return notices;
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
            {
                var alone = Enumerable.Range(0, rack.CellCount)
                    .Where(cell => Has(rack, aisle - 1, cell) != Has(rack, aisle, cell) && Enumerable.Range(0, rack.FloorCount).Any(floor => HasFloor(rack, aisle, cell, floor)))
                    .ToList();
                if (alone.Count > 0)
                    notices.Add("Pasillo entre " + rack.Lines[aisle - 1].Name + " y " + rack.Lines[aisle].Name + ", celda " + CellsText(alone) + ": el piso solo tiene apoyo de un lado." + (rack.Railing.Kind == MezzanineRailingKind.Rails ? " Donde falta la línea no lleva barandal." : string.Empty));
            }

            foreach (var access in rack.Accesses.Where(one => one.InAisle))
                foreach (var floor in Enumerable.Range(0, rack.FloorCount).Where(floor => MezzanineRails.Reaches(access, floor)))
                    if (MezzanineRails.EndAt(rack, access.At, access.Side, floor)?.End is MezzanineEnd end && end != MezzanineEnd.Railing && end != MezzanineEnd.Other)
                        notices.Add("«" + access.Name + "» llega al extremo " + (access.Side == MezzanineSide.Left ? "izquierdo" : "derecho") + " del pasillo entre " + rack.Lines[access.At - 1].Name + " y " + rack.Lines[access.At].Name
                            + ", donde el Piso " + (floor + 1) + " dice «" + MezzanineCatalog.LabelOf(end) + "». Ahí solo se dibuja «" + access.Name + "».");

            foreach (var access in rack.Accesses)
                foreach (var floor in Enumerable.Range(0, rack.FloorCount))
                    if (MezzanineRails.FaceOpened(rack, access, floor) is (int line, MezzanineFace face) && MezzanineRails.TakesRails(rack, line, access.At, floor, face) && MezzanineRails.FrontAt(rack, line, access.At, floor, face) is var there && there != MezzanineEnd.Railing && there != MezzanineEnd.Other)
                        notices.Add("«" + access.Name + "» llega a la línea " + rack.Lines[line].Name + " en la celda " + (access.At + 1) + ", donde el Piso " + (floor + 1) + " dice «" + MezzanineCatalog.LabelOf(there) + "». Ahí solo se dibuja «" + access.Name + "».");

            // The largueros over the ground are all that braces a line of single posts there.
            if (MezzanineRails.LevelAt(rack, MezzanineRails.Ground).BeamsBy == MezzanineRailBeams.Bracing && rack.Railing.Kind == MezzanineRailingKind.Rails)
                for (var line = 0; line < rack.Lines.Count; line++)
                    if (rack.Lines[line].Kind == MezzanineLineKind.Posts && RunsOf(rack, line) is { Count: > 0 } runs
                        && runs.Where(run => Enumerable.Range(run.First, run.Last - run.First + 1).All(cell => MezzanineRails.FrontAt(rack, line, cell, MezzanineRails.Ground, MezzanineFace.Up) != MezzanineEnd.Railing)).ToList() is { Count: > 0 } loose)
                        notices.Add("Línea " + rack.Lines[line].Name + ": en la planta baja ninguno de sus frentes" + (runs.Count > 1 ? " de la celda " + CellsText(loose.SelectMany(run => Enumerable.Range(run.First, run.Last - run.First + 1)).ToList()) : string.Empty)
                            + " lleva largueros, y sin ellos sus postes no tienen nada que los arriostre.");

            // The standard: a single post is reinforced up to the last floor, what rises over it alone.
            foreach (var post in rack.Posts.Where(post => !post.WholeReinforcement && post.Reinforcement < rack.Floors[rack.FloorCount - 1].Height && UsesOf(rack, post) > 0))
                notices.Add("«" + post.Name + "» " + (post.Reinforcement > 0.0 ? "solo va reforzado hasta " + MezzanineNumbers.Plain(post.Reinforcement) + " in" : "va sin refuerzo")
                    + ": un poste solo se refuerza hasta el último piso. Cámbialo en «Postes y cabeceras».");

            for (var line = 0; line < rack.Lines.Count; line++)
                for (var floor = 0; floor < rack.FloorCount; floor++)
                    if (MezzanineRails.LowLevels(rack, line, floor) is { Count: > 0 } low)
                        notices.Add("Línea " + rack.Lines[line].Name + ", celda " + CellsText(low) + ": arriba del Piso " + (floor + 1) + " sus niveles quedan más bajos que el barandal, y entre ellos no se pone.");

            // As the Selectivo places them, a level where they do not fit draws and counts none.
            var (front, perLevel) = (rack.Grating.Front, rack.Grating.PerLevel);
            var crowded = front <= 0.0 || perLevel <= 0 ? new List<int>() : Enumerable.Range(0, rack.CellCount)
                .Where(cell => Enumerable.Range(0, rack.Lines.Count).Any(line => HasGratings(TypeAt(rack, line, cell))) && SelectiveFrontalBuilder.PalletFit(rack.CellLengths[cell] ?? rack.BeamLength, front) < perLevel)
                .ToList();
            if (crowded.Count > 0)
                notices.Add("En la celda " + CellsText(crowded) + " no cabe" + (perLevel == 1 ? " la parrilla de " : "n " + perLevel + " parrillas de ") + MezzanineNumbers.Plain(front)
                    + " in por nivel: ahí no se dibuja ni se cuenta la que falta. Cambia su frente o cuántas van por nivel.");
            return notices;
        }

        /// <summary>Whether a level carries a shelf that is not a parrilla: one that has no block in the library.</summary>
        public static bool HasShelf(MezzanineLevel level) => level.Beam != MezzanineBeam.None && (level.Surface == MezzanineSurface.Sheet || level.Surface == MezzanineSurface.Mdf);

        private static bool HasGratings(MezzanineFrontType type) =>
            type != null && type.Sections.Any(section => section.Any(level => level.Beam != MezzanineBeam.None && level.Surface == MezzanineSurface.Grating));

        /// <summary>Cells said as ranges, counted from 1: «3», «1 a 4, 9».</summary>
        public static string CellsText(IReadOnlyList<int> cells) =>
            string.Join(", ", RunsOf(cells).Select(run => run.First == run.Last ? (run.First + 1).ToString() : (run.First + 1) + " a " + (run.Last + 1)));

        /// <summary>The cells a text like the ones of <see cref="CellsText"/> says, from 0 and sorted; null when it says another thing or one that is not from 1 to <paramref name="count"/>.</summary>
        public static IReadOnlyList<int> CellsOf(string text, int count)
        {
            var cells = new SortedSet<int>();
            foreach (var part in (text ?? string.Empty).Split(','))
            {
                var match = Regex.Match(part, @"^\s*([0-9]{1,4})(?:\s*(?:a|-)\s*([0-9]{1,4}))?\s*$", RegexOptions.IgnoreCase);
                if (!match.Success) return null;
                var first = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                var last = match.Groups[2].Success ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : first;
                if (first < 1 || last < first || last > count) return null;
                for (var cell = first; cell <= last; cell++) cells.Add(cell - 1);
            }

            return cells.ToArray();
        }

        /// <summary>The runs of consecutive numbers of a sorted list.</summary>
        public static IReadOnlyList<(int First, int Last)> RunsOf(IEnumerable<int> sorted)
        {
            var runs = new List<(int First, int Last)>();
            foreach (var one in sorted)
            {
                if (runs.Count > 0 && runs[runs.Count - 1].Last == one - 1) runs[runs.Count - 1] = (runs[runs.Count - 1].First, one);
                else runs.Add((one, one));
            }

            return runs;
        }

        /// <summary>The runs of cells with a front of a line.</summary>
        public static IReadOnlyList<(int First, int Last)> RunsOf(MezzanineRack rack, int line) =>
            RunsOf(Enumerable.Range(0, rack.CellCount).Where(cell => Has(rack, line, cell)));

        /// <summary>Whether an access is at the left or the right of the mezzanine: beside a line, or at the end of an aisle.</summary>
        public static bool IsAtSide(MezzanineAccess access) => access.Side == MezzanineSide.Left || access.Side == MezzanineSide.Right;

        /// <summary>Whether the mezzanine is whole and can be read, whatever its measures say: what a saved one must be.</summary>
        public static bool IsWhole(MezzanineRack rack) => rack != null && StructureProblem(rack) == null;

        /// <summary>
        /// What is missing or does not match between the parts: the lists of cells, floors and sections have one size, every reference points to
        /// something, and every number can be used. Null when the mezzanine is whole.
        /// </summary>
        public static string StructureProblem(MezzanineRack rack)
        {
            static bool Positive(double value) => value > 0.0 && !double.IsInfinity(value) && !double.IsNaN(value);
            static bool NotNegative(double value) => value >= 0.0 && !double.IsInfinity(value) && !double.IsNaN(value);
            static bool Joists(MezzanineJoists joists) => joists != null && joists.PerCell >= 0 && joists.Distance >= MinJoistDistance && Positive(joists.Distance);
            static bool Ids(IEnumerable<string> ids)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                return ids.All(id => !string.IsNullOrWhiteSpace(id) && seen.Add(id));
            }

            if (rack == null) return "No hay un mezzanine.";
            var (cells, floors) = (rack.CellCount, rack.FloorCount);
            if (cells < 1 || cells > MaxCells) return "El mezzanine debe tener de 1 a " + MaxCells + " celdas.";
            if (rack.Lines.Count < 1 || rack.Lines.Count > MaxLines) return "El mezzanine debe tener de 1 a " + MaxLines + " líneas.";
            if (floors < 1 || floors > MaxFloors) return "El mezzanine debe tener de 1 a " + MaxFloors + " pisos.";
            if (!Positive(rack.BeamLength) || rack.CellLengths.Any(length => length.HasValue && !Positive(length.Value))) return "Falta el largo de un larguero.";
            if (!Positive(rack.Depth) || !Positive(rack.PostPeralte)) return "Falta el fondo o el peralte del poste.";
            if (rack.Floors.Any(floor => floor == null || !Positive(floor.Height) || !Positive(floor.BeamPeralte))) return "A un piso le falta su altura o su peralte.";
            if (rack.Types.Count == 0 || !Ids(rack.Types.Select(type => type?.Id))) return "Faltan los tipos de frente.";
            if (rack.Types.Any(type => type.Sections.Count != floors + 1 || type.Inside.Count != floors
                || type.Sections.Any(section => section == null || section.Any(level => level == null || !Positive(level.Separation) || !Positive(level.BeamPeralte)))))
                return "Un tipo de frente no tiene sus niveles completos.";
            if (rack.Frames.Count == 0 || !Ids(rack.Frames.Select(frame => frame?.Id))) return "Faltan las cabeceras.";
            if (rack.Posts.Count == 0 || !Ids(rack.Posts.Select(post => post?.Id))) return "Faltan los postes sueltos.";
            if (rack.Frames.Concat(rack.Posts).Any(frame => !Positive(frame.Height) || !NotNegative(frame.Reinforcement) || !NotNegative(frame.PanelClear)))
                return "A una cabecera le falta una medida.";
            if (rack.Frames.Concat(rack.Posts).Any(frame => frame.Recipe is RackFrameConfiguration recipe && (!Positive(recipe.Height) || !Positive(recipe.Depth)
                || string.IsNullOrWhiteSpace(recipe.LeftPost?.PostCatalogId) || string.IsNullOrWhiteSpace(recipe.RightPost?.PostCatalogId))))
                return "A una cabecera editada le falta su alto, su fondo o un poste.";
            if (rack.LastLineId < 0 || rack.LastLineId > MaxLineId || rack.Lines.Any(line => line == null || line.Id < 1 || line.Id > MaxLineId) || rack.Lines.Select(line => line.Id).Distinct().Count() != rack.Lines.Count) return "Dos líneas tienen la misma identidad.";
            foreach (var line in rack.Lines)
            {
                var frames = FramesFor(rack, line.Kind);
                if (line.Cells.Count != cells || !Positive(line.Depth)) return "La línea «" + line.Name + "» no tiene todas sus celdas o le falta su fondo.";
                if (line.Cells.Any(cell => cell != null && (line.Kind == MezzanineLineKind.Posts ? cell != MezzanineRack.PostCell : TypeOf(rack, cell) == null)))
                    return "La línea «" + line.Name + "» usa un tipo de frente que no existe.";
                if (frames.All(frame => frame.Id != line.FrameId) || (line.OtherPosts.Count > 0 && frames.All(frame => frame.Id != line.OtherFrameId)))
                    return "La línea «" + line.Name + "» usa una cabecera que no existe.";
            }

            if (rack.Aisles.Count != rack.Lines.Count + 1) return "Los pasillos no corresponden a las líneas.";
            if (rack.Aisles.Any(aisle => aisle == null || !NotNegative(aisle.Width) || !Joists(aisle.Joists) || aisle.Floors.Count != cells
                || aisle.Floors.Any(one => one == null || one.Count != floors) || aisle.Left.Count != floors || aisle.Right.Count != floors))
                return "A un pasillo le faltan datos.";
            if (rack.Overrides.Any(one => one == null || one.Cell < 0 || one.Cell >= cells || one.Floor < 0 || one.Floor >= floors || rack.Lines.All(line => line.Id != one.LineId)))
                return "Un larguero elegido a mano no tiene su lugar.";
            if (rack.Openings.Any(one => one == null || one.Cell < 0 || one.Cell >= cells || one.Floor < MezzanineRails.Ground || one.Floor >= floors || rack.Lines.All(line => line.Id != one.LineId)))
                return "Lo que hay en un frente en lugar del barandal no tiene su lugar.";
            if (rack.Accesses.Any(one => one == null || one.At < 0 || one.To < 1 || one.To > floors || one.From < 0 || one.From >= one.To || !Positive(one.Width)
                || (one.InAisle ? !IsAtSide(one) || one.At < 1 || one.At >= rack.Lines.Count : one.At >= (IsAtSide(one) ? rack.Lines.Count : cells))))
                return "Una escalera o puerta no tiene su lugar.";
            if (rack.Railing == null || !NotNegative(rack.Railing.Rise)) return "Falta el barandal.";
            if (!Positive(rack.Railing.BeamPeralte) || rack.Railing.Beam == MezzanineBeam.None || rack.Railing.Levels == null || rack.Railing.Levels.Count != floors + 1 || rack.Railing.Levels.Any(level => level == null
                || level.Separators < 0 || level.Separators > MezzanineRails.MaxRails || level.Beams < 1 || level.Beams > MezzanineRails.MaxRails || !Positive(level.Top) || !Positive(level.Clear)) || rack.Railing.Levels[0].Separators > 0)
                return "Al barandal le falta una medida.";
            if (!Joists(rack.InsideJoists)) return "Faltan los entrepaños del piso.";
            if (rack.Grating == null || !NotNegative(rack.Grating.Front) || rack.Grating.PerLevel < 0 || rack.SeparatorsPerFrame < 0) return "Falta la parrilla o el número de separadores.";
            return null;
        }
    }
}
