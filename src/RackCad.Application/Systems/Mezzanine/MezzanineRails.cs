using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the rails of the railing, the only place that says where they go and how high: on every floor,
    /// separators from post to post across the end of an aisle, and largueros along a line, at a face with floor on one side and nothing on the other. Over the last
    /// floor, where no celosía closes it, also separators between the two posts of a cabecera, at the end of a rack.
    /// Lines, aisles, cells, posts and floors are counted from 0.
    /// </summary>
    public static class MezzanineRails
    {
        public const int MaxRails = 12;

        // How far under and over the hole it hangs from each piece reaches (inches), measured on the blocks of the library. A larguero reaches with its mensula;
        // its height is the one of its own upper edge (BeamEdge).
        private const double BeamBelow = 1.0625;
        private const double BeamAbove = 5.0625;

        private static (double Below, double Above) ReachOf(MezzanineSeparator separator) => separator == MezzanineSeparator.Structural ? (1.0, 5.0) : (0.6875, 3.0835);

        private static double BeamEdge(MezzanineRack rack, MezzanineGrid grid) => rack.Railing.Beam == MezzanineBeam.Tube ? grid.TubeRise : grid.BeamRise;

        // ------------------------------------------------------------------ where

        /// <summary>
        /// The posts where an aisle is closed at a floor: the ones where its floor starts or ends and both lines have a post. At its ends (<see cref="EndsOf"/>) only
        /// where it says railing and no stair nor gate arrives; the side of a hole is always closed.
        /// </summary>
        public static IReadOnlyList<int> AislePosts(MezzanineRack rack, int aisle, int floor)
        {
            if (!Has(rack) || !rack.Railing.Ends || aisle < 1 || aisle >= rack.Lines.Count) return Array.Empty<int>();
            var runs = MezzanineRules.RunsOf(Enumerable.Range(0, rack.CellCount).Where(cell => MezzanineRules.HasFloor(rack, aisle, cell, floor)));
            var (first, last) = EndsOf(rack, aisle);
            var posts = new List<int>();
            for (var run = 0; run < runs.Count; run++)
            {
                if (run > 0 || runs[run].First > first || (rack.Aisles[aisle].Left[floor] == MezzanineEnd.Railing && !HasAccess(rack, aisle, MezzanineSide.Left, floor))) posts.Add(runs[run].First);
                if (run < runs.Count - 1 || runs[run].Last < last || (rack.Aisles[aisle].Right[floor] == MezzanineEnd.Railing && !HasAccess(rack, aisle, MezzanineSide.Right, floor))) posts.Add(runs[run].Last + 1);
            }

            return posts.Where(post => MezzanineRules.HasPost(rack, aisle - 1, post) && MezzanineRules.HasPost(rack, aisle, post)).ToList();
        }

        /// <summary>
        /// Whether the cabecera of a line is closed over the last floor, between its two posts: where the floor inside the rack ends, at an end of the line
        /// (<see cref="IsEndClosed"/>) or beside a front with neither floor nor load levels. Under that floor its celosía closes it. A stair or a gate beside the line
        /// leaves its end open.
        /// </summary>
        public static bool IsFrameClosed(MezzanineRack rack, int line, int post)
        {
            if (!Has(rack) || !rack.Railing.Ends || rack.Lines[line].Kind == MezzanineLineKind.Posts || rack.Lines[line].Depth <= 2 * MezzanineRules.PostDepth) return false;
            var top = rack.FloorCount - 1;
            var sides = (Before: Inside(rack, line, post - 1, top), After: Inside(rack, line, post, top));
            if (sides != (Side.Nothing, Side.Walked) && sides != (Side.Walked, Side.Nothing)) return false;
            var (side, beyond) = sides.After == Side.Walked ? (MezzanineSide.Left, post - 1) : (MezzanineSide.Right, post);
            return MezzanineRules.Has(rack, line, beyond) || (IsEndClosed(rack, line, post, side) && !rack.Accesses.Any(Opens));

            // It arrives at the end of the whole line, not at the one of a stretch in the middle.
            bool Opens(MezzanineAccess access) => !access.InAisle && access.Side == side && access.At == line && Reaches(access, top)
                && (side == MezzanineSide.Left ? Enumerable.Range(0, post) : Enumerable.Range(post, rack.CellCount - post)).All(cell => !MezzanineRules.Has(rack, line, cell));
        }

        /// <summary>Whether an end of a line, or of one of its stretches, is closed at the last floor: the mark of the line says so and it has no wall behind (<see cref="IsBacked"/>).</summary>
        internal static bool IsEndClosed(MezzanineRack rack, int line, int post, MezzanineSide side) =>
            rack.Railing.Ends && (side == MezzanineSide.Left ? rack.Lines[line].RailLeft : rack.Lines[line].RailRight)
            && !MezzanineRules.Has(rack, line, side == MezzanineSide.Left ? post - 1 : post) && !IsBacked(rack, line, post, side);

        /// <summary>What there is at an end of an aisle at a floor, and its post; null where that floor does not get to the end, or between racks joined by separators.</summary>
        public static (MezzanineEnd End, int Post)? EndAt(MezzanineRack rack, int aisle, MezzanineSide side, int floor)
        {
            if (MezzanineRules.IsEdge(rack, aisle)) return null;
            var cells = Enumerable.Range(0, rack.CellCount).Where(cell => MezzanineRules.HasFloor(rack, aisle, cell, floor)).ToList();
            if (cells.Count == 0) return null;
            var ((first, last), one) = (EndsOf(rack, aisle), rack.Aisles[aisle]);
            return side == MezzanineSide.Left ? cells[0] <= first ? (one.Left[floor], cells[0]) : null
                : cells[cells.Count - 1] >= last ? (one.Right[floor], cells[cells.Count - 1] + 1) : null;
        }

        /// <summary>Whether a stair or a gate arrives at an end of an aisle at a floor.</summary>
        internal static bool HasAccess(MezzanineRack rack, int aisle, MezzanineSide side, int floor) =>
            rack.Accesses.Any(access => access.InAisle && access.Side == side && access.At == aisle && Reaches(access, floor));

        /// <summary>
        /// Whether the end of a line at a post has a wall or another mezzanine behind it at the last floor: the aisles that end there, at its sides, all give to one.
        /// Nobody can fall from it, so its posts do not rise. Where a stair or a gate arrives there is no wall.
        /// </summary>
        public static bool IsBacked(MezzanineRack rack, int line, int post, MezzanineSide side)
        {
            var top = rack.FloorCount - 1;
            var ends = new[] { line, line + 1 }.Select(aisle => (Aisle: aisle, End: EndAt(rack, aisle, side, top))).Where(one => one.End?.Post == post).ToList();
            return ends.Count > 0 && ends.All(one => one.End.Value.End is MezzanineEnd.Wall or MezzanineEnd.Mezzanine && !HasAccess(rack, one.Aisle, side, top));
        }

        /// <summary>Whether the mark of an end of a line has something to decide: one of its stretches starts or ends at that side with no wall behind (<see cref="IsBacked"/>).</summary>
        public static bool CanRise(MezzanineRack rack, int line, MezzanineSide side) =>
            MezzanineRules.RunsOf(rack, line).Any(run => !IsBacked(rack, line, side == MezzanineSide.Left ? run.First : run.Last + 1, side));

        /// <summary>The first and the last cell of an aisle: the ones that both its lines have; all of them where the lines share none.</summary>
        internal static (int First, int Last) EndsOf(MezzanineRack rack, int aisle)
        {
            var cells = Enumerable.Range(0, rack.CellCount).Where(cell => MezzanineRules.Has(rack, aisle - 1, cell) && MezzanineRules.Has(rack, aisle, cell)).ToList();
            return cells.Count == 0 ? (0, rack.CellCount - 1) : (cells[0], cells[cells.Count - 1]);
        }

        /// <summary>
        /// Whether the face of a front has rails at a floor: someone walks at one of its sides and at the other there is nothing to walk on nor to stop at. Load levels
        /// over the floor close it, and so do the ones of the rack at the other side of a separator. In a line of posts, its only face is
        /// <see cref="MezzanineFace.Up"/>. A stair or a gate over or under the cell leaves open the face where the floor of that side starts.
        /// </summary>
        public static bool IsAlong(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (!Has(rack) || !rack.Railing.LongFaces || floor < 0 || floor >= rack.FloorCount || !MezzanineRules.Has(rack, line, cell)) return false;
            if (rack.Lines[line].Kind == MezzanineLineKind.Posts && face == MezzanineFace.Down) return false;
            var sides = SidesOf(rack, line, cell, floor, face);
            return (sides == (Side.Walked, Side.Nothing) || sides == (Side.Nothing, Side.Walked)) && !rack.Accesses.Any(Opens);

            // The first face of the cell from that side with anything before or after it, where there is nothing before it.
            bool Opens(MezzanineAccess access)
            {
                if (access.At != cell || MezzanineRules.IsAtSide(access) || !Reaches(access, floor)) return false;
                var faces = Enumerable.Range(0, rack.Lines.Count).Where(at => MezzanineRules.Has(rack, at, cell))
                    .SelectMany(at => MezzanineRules.FacesOf(rack.Lines[at].Kind).Select(one => (Line: at, Face: one)))
                    .Where(one => SidesOf(rack, one.Line, cell, floor, one.Face) != (Side.Nothing, Side.Nothing)).ToList();
                return access.Side == MezzanineSide.Top ? faces[0] == (line, face) && sides.Over == Side.Nothing : faces[faces.Count - 1] == (line, face) && sides.Under == Side.Nothing;
            }
        }

        // What there is over and under a face, in the plan. In a line of posts, at either side of it.
        private static (Side Over, Side Under) SidesOf(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (rack.Lines[line].Kind == MezzanineLineKind.Posts) return (Beyond(rack, line, line - 1, cell, floor), Beyond(rack, line + 1, line + 1, cell, floor));
            var inside = Inside(rack, line, cell, floor);
            return face == MezzanineFace.Up ? (Beyond(rack, line, line - 1, cell, floor), inside) : (inside, Beyond(rack, line + 1, line + 1, cell, floor));
        }

        /// <summary>
        /// The cells of a line of racks where the load levels over a floor stand between someone and nothing but do not reach as high as the rails: they carry none,
        /// as they would be among the levels, and it has to be looked at.
        /// </summary>
        internal static IReadOnlyList<int> LowLevels(MezzanineRack rack, int line, int floor)
        {
            if (!Has(rack) || !rack.Railing.LongFaces || rack.Lines[line].Kind == MezzanineLineKind.Posts) return Array.Empty<int>();
            return Enumerable.Range(0, rack.CellCount).Where(cell =>
            {
                if (!MezzanineRules.Has(rack, line, cell) || Inside(rack, line, cell, floor) != Side.Closed) return false;
                var sides = (Beyond(rack, line, line - 1, cell, floor), Beyond(rack, line + 1, line + 1, cell, floor));
                if (sides != (Side.Walked, Side.Nothing) && sides != (Side.Nothing, Side.Walked)) return false;
                var (height, highest) = (0.0, 0.0);
                foreach (var level in MezzanineRules.TypeAt(rack, line, cell).Sections[floor + 1])
                {
                    height += level.Separation;
                    if (level.Beam != MezzanineBeam.None) highest = height;
                }

                return highest - MezzanineRules.DeckThickness < rack.Railing.Top - SelectiveRackDefaults.TroquelPaso;
            }).ToList();
        }

        /// <summary>Whether the post of a face carries rails over the last floor, so it has to rise. In a line of posts, its only one is asked at <see cref="MezzanineFace.Up"/>.</summary>
        internal static bool NeedsPost(MezzanineRack rack, int line, int post, MezzanineFace face)
        {
            if (!Has(rack)) return false;
            var top = rack.FloorCount - 1;
            return HoldsAlong(rack, line, post, top, face) || HoldsAcross(rack, line, post, top, face) || IsFrameClosed(rack, line, post);
        }

        private static bool HoldsAlong(MezzanineRack rack, int line, int post, int floor, MezzanineFace face) => IsAlong(rack, line, post - 1, floor, face) || IsAlong(rack, line, post, floor, face);

        private static bool HoldsAcross(MezzanineRack rack, int line, int post, int floor, MezzanineFace face)
        {
            var isPosts = rack.Lines[line].Kind == MezzanineLineKind.Posts;
            return ((isPosts || face == MezzanineFace.Up) && AislePosts(rack, line, floor).Contains(post))
                || ((isPosts || face == MezzanineFace.Down) && AislePosts(rack, line + 1, floor).Contains(post));
        }

        private static bool Has(MezzanineRack rack) => rack.Railing.Kind == MezzanineRailingKind.Rails && rack.Railing.Rails > 0;

        internal static bool Reaches(MezzanineAccess access, int floor) => access.To == floor + 1 || (access.Kind == MezzanineAccessKind.Stair && access.From == floor + 1);

        private enum Side
        {
            Nothing,
            Walked,
            Closed,
        }

        // Inside a front of a rack; where the line has none, nothing. Its levels over the floor close it even where there is floor under them.
        private static Side Inside(MezzanineRack rack, int line, int cell, int floor)
        {
            var type = MezzanineRules.TypeAt(rack, line, cell);
            return type == null ? Side.Nothing : type.Sections[floor + 1].Any(level => level.Beam != MezzanineBeam.None) ? Side.Closed
                : MezzanineRules.HasInside(type, floor) ? Side.Walked : Side.Nothing;
        }

        // At the other side of a face: the floor of the aisle, or what the rack across a separator has.
        private static Side Beyond(MezzanineRack rack, int aisle, int next, int cell, int floor) => MezzanineRules.HasFloor(rack, aisle, cell, floor) ? Side.Walked
            : !MezzanineRules.IsEdge(rack, aisle) && rack.Aisles[aisle].Use == MezzanineAisleUse.Separator ? Inside(rack, next, cell, floor) : Side.Nothing;

        // ------------------------------------------------------------------ how high

        /// <summary>The holes of the separators over a floor, from the lowest up.</summary>
        public static IReadOnlyList<double> SeparatorYs(MezzanineRack rack, MezzanineGrid grid, int floor)
        {
            var (below, above) = ReachOf(rack.Railing.Separator);
            return Levels(rack, MezzanineRules.WalkedY(rack, grid, floor), grid.SeparatorBase, grid.Pitch, below, above);
        }

        /// <summary>
        /// The holes of the separators between the two posts of a cabecera, over the last floor; none where it is not closed (<see cref="IsFrameClosed"/>). A cabecera
        /// higher than the floor closes by itself up to the highest horizontal of its celosía, which is under the end of its posts: only the ones over it are left.
        /// </summary>
        public static IReadOnlyList<double> FrameYs(MezzanineAssembly assembly, int line, int post)
        {
            var rack = assembly.Rack;
            if (!IsFrameClosed(rack, line, post)) return Array.Empty<double>();
            var ys = SeparatorYs(rack, assembly.Grid, rack.FloorCount - 1);
            if (ys[0] > MezzanineRules.HeightOf(MezzanineRules.FrameAt(rack, line, post), assembly.Height)) return ys;
            var closed = assembly.CabeceraAt(line, post).Horizontals.Select(horizontal => horizontal.Elevation).DefaultIfEmpty(0.0).Max();
            return ys.Where(y => y > closed).ToList();
        }

        /// <summary>The holes of the rail largueros over a floor, from the lowest up.</summary>
        public static IReadOnlyList<double> BeamYs(MezzanineRack rack, MezzanineGrid grid, int floor) =>
            Levels(rack, MezzanineRules.WalkedY(rack, grid, floor), grid.Base, grid.Pitch, BeamBelow, BeamEdge(rack, grid));

        /// <summary>How far over the floor the upper edge of each rail is, from the lowest up: the separators, and the largueros. It is the same on every floor.</summary>
        public static (IReadOnlyList<double> Separators, IReadOnlyList<double> Beams) EdgesOf(MezzanineRack rack, MezzanineGrid grid)
        {
            var floor = MezzanineRules.WalkedY(rack, grid, 0);
            return (SeparatorYs(rack, grid, 0).Select(y => y + ReachOf(rack.Railing.Separator).Above - floor).ToList(), BeamYs(rack, grid, 0).Select(y => y + BeamEdge(rack, grid) - floor).ToList());
        }

        // The lowest hole whose piece clears the floor, the one whose upper edge is closest to the top asked, and the ones closest to an even split between them.
        private static IReadOnlyList<double> Levels(MezzanineRack rack, double walked, double first, double pitch, double below, double above)
        {
            var count = rack.Railing.Rails;
            var lowest = first + Math.Max(0.0, Math.Ceiling((walked + below - first) / pitch - 1e-9)) * pitch;
            double Closest(double y) => first + Math.Round((y - first) / pitch, MidpointRounding.AwayFromZero) * pitch;
            var highest = Math.Max(lowest, Closest(walked + rack.Railing.Top - above));
            return count == 1 ? new[] { highest } : Enumerable.Range(0, count).Select(rail => Closest(lowest + (highest - lowest) * rail / (count - 1))).ToList();
        }

        // ------------------------------------------------------------------ what is wrong

        /// <summary>What keeps the rails from being drawn: they do not fit one over another, they reach the next floor, or the posts of the last one are too short.</summary>
        internal static IEnumerable<string> ErrorsOf(MezzanineAssembly assembly)
        {
            var (rack, grid) = (assembly.Rack, assembly.Grid);
            if (!Has(rack)) yield break;
            var (below, above) = ReachOf(rack.Railing.Separator);
            var top = rack.FloorCount - 1;
            foreach (var (name, height, reach, ys, floors) in new (string, double, double, Func<int, IReadOnlyList<double>>, IReadOnlyList<int>)[]
                     {
                         ("separadores", below + above, above, floor => SeparatorYs(rack, grid, floor), Floors(floor => Enumerable.Range(1, rack.Lines.Count).Any(aisle => AislePosts(rack, aisle, floor).Count > 0)
                             || (floor == top && Enumerable.Range(0, rack.Lines.Count).Any(line => Enumerable.Range(0, rack.CellCount + 1).Any(post => FrameYs(assembly, line, post).Count > 0))))),
                         ("largueros", BeamBelow + BeamAbove, BeamAbove, floor => BeamYs(rack, grid, floor), Floors(floor => AlongAt(rack, floor).Any())),
                     })
            {
                if (floors.Count == 0) continue;
                var first = ys(floors[0]);
                if (first.Zip(first.Skip(1), (one, next) => next - one).Any(apart => apart < height - 1e-6))
                {
                    yield return "Barandal: no caben " + rack.Railing.Rails + " " + name + " hasta " + MezzanineNumbers.Plain(rack.Railing.Top) + " in del piso. Pon menos o súbelo.";
                    continue;
                }

                foreach (var floor in floors.Where(floor => floor < top))
                    if (ys(floor).Last() + reach > MezzanineRules.FloorY(rack, grid, floor + 1) - BeamBelow)
                        yield return "Barandal del Piso " + (floor + 1) + ": los " + name + " llegan hasta el larguero del Piso " + (floor + 2) + ". Baja la altura del barandal.";
            }

            // Over the last floor the rails hang from what the posts rise.
            var needed = 0.0;
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                    {
                        if (!MezzanineRules.HasPost(rack, line, post)) continue;
                        var highest = Math.Max(HoldsAlong(rack, line, post, top, face) ? BeamYs(rack, grid, top).Last() + BeamAbove : 0.0,
                            HoldsAcross(rack, line, post, top, face) || FrameYs(assembly, line, post).Count > 0 ? SeparatorYs(rack, grid, top).Last() + above : 0.0);
                        needed = Math.Max(needed, highest - MezzanineRules.HeightOf(MezzanineRules.FrameAt(rack, line, post), assembly.Height));
                    }

            if (needed > rack.Railing.Rise + 1e-6)
                yield return "Barandal: en el último piso los postes deben subir al menos " + MezzanineNumbers.Plain(Math.Ceiling(needed)) + " in sobre la cabecera para llevar el barandal de " + MezzanineNumbers.Plain(rack.Railing.Top) + " in.";

            IReadOnlyList<int> Floors(Func<int, bool> has) => Enumerable.Range(0, rack.FloorCount).Where(has).ToList();
        }

        /// <summary>Every front and face with rails at a floor.</summary>
        internal static IEnumerable<(int Line, int Cell, MezzanineFace Face)> AlongAt(MezzanineRack rack, int floor)
        {
            for (var line = 0; line < rack.Lines.Count; line++)
                foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                    for (var cell = 0; cell < rack.CellCount; cell++)
                        if (IsAlong(rack, line, cell, floor, face)) yield return (line, cell, face);
        }
    }
}
