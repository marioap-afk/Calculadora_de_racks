using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>What ties the two posts of a cabecera over the last floor, where they rise as railing.</summary>
    public enum MezzanineBrace
    {
        None = 0,

        /// <summary>Both rise: the celosía of the cabecera goes on up to their end.</summary>
        Celosia = 1,

        /// <summary>Only the front one rises, the one at <see cref="MezzanineFace.Up"/>: a diagonal holds it from the end of the other.</summary>
        Front = 2,

        /// <summary>Only the back one rises.</summary>
        Back = 3,
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the railing between the posts, the only place that says where it goes and how high: on every floor, separators from post to post
    /// across the end of an aisle and largueros along a line, at a face with floor on one side and nothing on the other; under Floor 1, the largueros that brace a
    /// line of single posts; and over the last floor, the celosía or the diagonal between the two posts of a cabecera.
    /// Lines, aisles, cells, posts and floors are counted from 0; <see cref="Ground"/> is the ground.
    /// </summary>
    public static class MezzanineRails
    {
        public const int MaxRails = 12;

        /// <summary>The number of the ground where a floor is asked.</summary>
        public const int Ground = -1;

        /// <summary>What a floor has when nobody has said another thing: three rails up to 48 in.</summary>
        public static MezzanineRailLevel FloorLevel { get; } = new MezzanineRailLevel(3, MezzanineRailBeams.Railing, 3, 48, 48);

        /// <summary>What the ground has when nobody has said another thing: only the largueros that brace the single posts.</summary>
        public static MezzanineRailLevel GroundLevel { get; } = FloorLevel with { Separators = 0, BeamsBy = MezzanineRailBeams.Bracing };

        /// <summary>What a mezzanine of so many floors starts with.</summary>
        public static IReadOnlyList<MezzanineRailLevel> LevelsFor(int floors) => Enumerable.Repeat(FloorLevel, floors).Prepend(GroundLevel).ToArray();

        /// <summary>What the railing has over a floor, or over the ground.</summary>
        public static MezzanineRailLevel LevelAt(MezzanineRack rack, int floor) => rack.Railing.Levels[floor + 1];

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
            if (!Has(rack) || !rack.Railing.Ends || LevelAt(rack, floor).Separators == 0 || aisle < 1 || aisle >= rack.Lines.Count) return Array.Empty<int>();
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

        /// <summary>Whether a post is at the side of a hole of its rack over the last floor: the floor inside ends at a front with neither floor nor load levels. Its whole cabecera closes it.</summary>
        internal static bool IsBesideHole(MezzanineRack rack, int line, int post)
        {
            if (!Has(rack) || !rack.Railing.Ends || !MezzanineRules.Has(rack, line, post - 1) || !MezzanineRules.Has(rack, line, post)) return false;
            var top = rack.FloorCount - 1;
            var sides = (Inside(rack, line, post - 1, top), Inside(rack, line, post, top));
            return sides == (Side.Nothing, Side.Walked) || sides == (Side.Walked, Side.Nothing);
        }

        /// <summary>
        /// What ties the two posts of the cabecera of a line over the last floor: the celosía where both rise, a diagonal where only one does. Where a stair or a gate
        /// beside the line arrives at that end nothing does, as it would close the way. A single post has no other to be tied to.
        /// </summary>
        public static MezzanineBrace BraceAt(MezzanineRack rack, int line, int post) =>
            BraceOf(rack, line, post, MezzanineRules.HasRailing(rack, line, post, MezzanineFace.Up), MezzanineRules.HasRailing(rack, line, post, MezzanineFace.Down));

        /// <summary>The same, for a post whose rising is already known.</summary>
        internal static MezzanineBrace BraceOf(MezzanineRack rack, int line, int post, bool front, bool back) =>
            (!front && !back) || rack.Lines[line].Kind == MezzanineLineKind.Posts || rack.Lines[line].Depth <= 2 * MezzanineRules.PostDepth || IsOpen(rack, line, post) ? MezzanineBrace.None
                : front && back ? MezzanineBrace.Celosia : front ? MezzanineBrace.Front : MezzanineBrace.Back;

        // Whether a stair or a gate beside the line arrives over the last floor at that end of it: the one of the whole line, not of a stretch in the middle.
        private static bool IsOpen(MezzanineRack rack, int line, int post) =>
            rack.Accesses.Any(access => !access.InAisle && access.At == line && MezzanineRules.IsAtSide(access) && Reaches(access, rack.FloorCount - 1)
                && Enumerable.Range(0, rack.CellCount).Where(cell => MezzanineRules.Has(rack, line, cell)).ToList() is { Count: > 0 } cells
                && post == (access.Side == MezzanineSide.Left ? cells[0] : cells[cells.Count - 1] + 1));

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
        /// Whether the end of a line at a post has a wall or another mezzanine behind it at the last floor: the aisles that end there, at its sides, all give to one. The ones
        /// of a fondo are the ones of its whole rack, as between its fondos there are none. Nobody can fall from it, so its posts do not rise. Where a stair or a gate arrives there is no wall.
        /// </summary>
        public static bool IsBacked(MezzanineRack rack, int line, int post, MezzanineSide side)
        {
            var top = rack.FloorCount - 1;
            var (first, last) = MezzanineRules.RackOf(rack, line);
            var ends = new[] { first, last + 1 }.Select(aisle => (Aisle: aisle, End: EndAt(rack, aisle, side, top))).Where(one => one.End?.Post == post).ToList();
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
        /// Whether the face of a front has rails at a floor: it is a place for them (<see cref="TakesRails"/>), the mezzanine has them there, nobody has said another thing of
        /// that front (<see cref="FrontAt"/>) and no stair nor gate over or under the cell arrives at it (<see cref="FaceOpened"/>).
        ///
        /// <para>Over the ground nobody falls: the largueros brace the lines of single posts, all along them, whatever is marked for the long faces. A rack has the ones of
        /// its levels and the celosía of its cabeceras.</para>
        /// </summary>
        public static bool IsAlong(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face) =>
            Has(rack) && TakesRails(rack, line, cell, floor, face) && LinesHaveRailing(rack, floor)
            && FrontAt(rack, line, cell, floor, face) == MezzanineEnd.Railing && !IsReached(rack, line, cell, floor, face);

        /// <summary>
        /// Whether the mezzanine has railing along the lines at a floor, wherever it is a place for it (<see cref="TakesRails"/>): its largueros, or only the posts that rise
        /// over the last one.
        /// </summary>
        public static bool LinesHaveRailing(MezzanineRack rack, int floor) => (floor == Ground || rack.Railing.LongFaces)
            && (Has(rack) ? LevelAt(rack, floor).BeamsBy != MezzanineRailBeams.None : floor == rack.FloorCount - 1 && rack.Railing.Rise > 0.0);

        /// <summary>
        /// Whether the face of a front is a place for rails, or for what there is instead of them: at a floor, someone walks at one of its sides and at the other there is
        /// nothing to walk on nor to stop at. Load levels over the floor close it, and so do the ones of the rack at the other side of a separator. In a line of posts, its
        /// only face is <see cref="MezzanineFace.Up"/>, and at the ground all its fronts are.
        /// </summary>
        public static bool TakesRails(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (floor < Ground || floor >= rack.FloorCount || !MezzanineRules.Has(rack, line, cell)) return false;
            var isPosts = rack.Lines[line].Kind == MezzanineLineKind.Posts;
            if (isPosts && face == MezzanineFace.Down) return false;
            if (floor == Ground) return isPosts;
            var sides = SidesOf(rack, line, cell, floor, face);
            return sides == (Side.Walked, Side.Nothing) || sides == (Side.Nothing, Side.Walked);
        }

        /// <summary>What was said there is at the face of a front at a floor or at the ground; the railing where nobody has said another thing.</summary>
        public static MezzanineEnd FrontAt(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (rack.Openings.Count == 0) return MezzanineEnd.Railing;
            var id = rack.Lines[line].Id;
            foreach (var one in rack.Openings)
                if (one.Cell == cell && one.Floor == floor && one.Face == face && one.LineId == id) return one.End;
            return MezzanineEnd.Railing;
        }

        /// <summary>Whether a stair or a gate over or under the cell arrives at that face.</summary>
        internal static bool IsReached(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face) =>
            rack.Accesses.Any(access => access.At == cell && FaceOpened(rack, access, floor) == (line, face));

        /// <summary>
        /// The face that a stair or a gate over or under a cell leaves open at a floor: the first one from its side with anything before or after it, where there is nothing
        /// before it. Null where there is none, and over the ground, where it goes by in front of the posts.
        /// </summary>
        internal static (int Line, MezzanineFace Face)? FaceOpened(MezzanineRack rack, MezzanineAccess access, int floor)
        {
            if (floor == Ground || MezzanineRules.IsAtSide(access) || !Reaches(access, floor)) return null;
            var isTop = access.Side == MezzanineSide.Top;
            foreach (var line in isTop ? Enumerable.Range(0, rack.Lines.Count) : Enumerable.Range(0, rack.Lines.Count).Reverse())
            {
                if (!MezzanineRules.Has(rack, line, access.At)) continue;
                var faces = MezzanineRules.FacesOf(rack.Lines[line].Kind);
                foreach (var face in isTop ? faces : faces.Reverse())
                    if (SidesOf(rack, line, access.At, floor, face) is var sides && sides != (Side.Nothing, Side.Nothing)) return (isTop ? sides.Over : sides.Under) == Side.Nothing ? (line, face) : null;
            }

            return null;
        }

        /// <summary>
        /// Whether a face that looks at nothing has a wall or another mezzanine there at the last floor: nobody can fall from it, so that front does not ask its posts to rise.
        /// Where a stair or a gate arrives there is no wall, as at the ends of the aisles (<see cref="IsBacked"/>), nor where its load levels close that front and there is
        /// nothing to choose (<see cref="TakesRails"/>).
        /// </summary>
        internal static bool IsWalled(MezzanineRack rack, int line, int cell, MezzanineFace face) =>
            TakesRails(rack, line, cell, rack.FloorCount - 1, face) && FrontAt(rack, line, cell, rack.FloorCount - 1, face) is MezzanineEnd.Wall or MezzanineEnd.Mezzanine && !IsReached(rack, line, cell, rack.FloorCount - 1, face);

        /// <summary>
        /// Whether what there is at a face instead of the railing is at its upper side, as the plan is read: where nothing is walked on. At the ground, outside the mezzanine.
        /// </summary>
        internal static bool IsOver(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (floor != Ground) return SidesOf(rack, line, cell, floor, face).Over == Side.Nothing;
            bool Any(int first, int count) => Enumerable.Range(first, count).Any(at => MezzanineRules.Has(rack, at, cell));
            return !Any(0, line) || Any(line + 1, rack.Lines.Count - line - 1);
        }

        // What there is over and under a face, in the plan. In a line of posts, at either side of it.
        private static (Side Over, Side Under) SidesOf(MezzanineRack rack, int line, int cell, int floor, MezzanineFace face)
        {
            if (rack.Lines[line].Kind == MezzanineLineKind.Posts) return (Beyond(rack, line, line - 1, cell, floor), Beyond(rack, line + 1, line + 1, cell, floor));
            var inside = Inside(rack, line, cell, floor);
            return face == MezzanineFace.Up ? (Beyond(rack, line, line - 1, cell, floor), inside) : (inside, Beyond(rack, line + 1, line + 1, cell, floor));
        }

        /// <summary>
        /// The cells of a line of racks where the load levels over a floor stand between someone and nothing but do not reach as high as its railing: they carry none,
        /// as it would be among the levels, and it has to be looked at.
        /// </summary>
        internal static IReadOnlyList<int> LowLevels(MezzanineRack rack, int line, int floor)
        {
            if (!Has(rack) || !rack.Railing.LongFaces || LevelAt(rack, floor).BeamsBy != MezzanineRailBeams.Railing || rack.Lines[line].Kind == MezzanineLineKind.Posts) return Array.Empty<int>();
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

                return highest - MezzanineRules.DeckThickness < LevelAt(rack, floor).Top - SelectiveRackDefaults.TroquelPaso;
            }).ToList();
        }

        /// <summary>Whether the post of a face carries rails over the last floor, so it has to rise. In a line of posts, its only one is asked at <see cref="MezzanineFace.Up"/>.</summary>
        internal static bool NeedsPost(MezzanineRack rack, int line, int post, MezzanineFace face)
        {
            if (!Has(rack)) return false;
            var top = rack.FloorCount - 1;
            return HoldsAlong(rack, line, post, top, face) || HoldsAcross(rack, line, post, top, face) || IsBesideHole(rack, line, post);
        }

        private static bool HoldsAlong(MezzanineRack rack, int line, int post, int floor, MezzanineFace face) => IsAlong(rack, line, post - 1, floor, face) || IsAlong(rack, line, post, floor, face);

        private static bool HoldsAcross(MezzanineRack rack, int line, int post, int floor, MezzanineFace face)
        {
            var isPosts = rack.Lines[line].Kind == MezzanineLineKind.Posts;
            return ((isPosts || face == MezzanineFace.Up) && AislePosts(rack, line, floor).Contains(post))
                || ((isPosts || face == MezzanineFace.Down) && AislePosts(rack, line + 1, floor).Contains(post));
        }

        private static bool Has(MezzanineRack rack) => rack.Railing.Kind == MezzanineRailingKind.Rails;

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

        /// <summary>Whether there is anything over and under a line in a cell: the floor of the aisle, or the floor or the load levels of the rack across a separator.</summary>
        internal static (bool Over, bool Under) SomethingBeside(MezzanineRack rack, int line, int cell, int floor) =>
            (Beyond(rack, line, line - 1, cell, floor) != Side.Nothing, Beyond(rack, line + 1, line + 1, cell, floor) != Side.Nothing);

        // ------------------------------------------------------------------ how high

        /// <summary>The holes of the separators over a floor, from the lowest up; none over the ground.</summary>
        public static IReadOnlyList<double> SeparatorYs(MezzanineRack rack, MezzanineGrid grid, int floor)
        {
            var (below, above) = ReachOf(rack.Railing.Separator);
            var level = LevelAt(rack, floor);
            return Levels(level.Separators, WalkedAt(rack, grid, floor), level.Top, grid.SeparatorBase, grid.Pitch, below, above);
        }

        /// <summary>
        /// The holes of the largueros over a floor or over the ground, from the lowest up. The ones that brace are evenly spread up to the next floor or, over the last
        /// one, up to the end of the shortest post that carries them: the fewest that leave no more than their clear from one to the next.
        /// </summary>
        public static IReadOnlyList<double> BeamYs(MezzanineRack rack, MezzanineGrid grid, int floor)
        {
            var level = LevelAt(rack, floor);
            if (level.BeamsBy == MezzanineRailBeams.None) return Array.Empty<double>();
            if (level.BeamsBy == MezzanineRailBeams.Railing) return Levels(level.Beams, WalkedAt(rack, grid, floor), level.Top, grid.Base, grid.Pitch, BeamBelow, BeamEdge(rack, grid));
            var low = floor == Ground ? 0.0 : MezzanineRules.FloorY(rack, grid, floor);
            var high = floor < rack.FloorCount - 1 ? MezzanineRules.FloorY(rack, grid, floor + 1) : EndOfPosts(rack, grid);
            for (var count = (int)Math.Clamp(Math.Ceiling((high - low) / level.Clear - 1e-9) - 1, 0, MaxRails + 1); ; count++)
            {
                var ys = Enumerable.Range(1, count).Select(rail => Closest(low + (high - low) * rail / (count + 1), grid.Base, grid.Pitch)).ToList();
                if (count > MaxRails || ys.Append(high).Zip(ys.Prepend(low), (next, one) => next - one).All(apart => apart <= level.Clear + 1e-6)) return ys;
            }
        }

        // Where the shortest of the posts that carry largueros over the last floor ends: they are at the same heights in all of them.
        private static double EndOfPosts(MezzanineRack rack, MezzanineGrid grid)
        {
            var (automatic, top) = (MezzanineRules.AutomaticHeight(rack, grid), rack.FloorCount - 1);
            return rack.Railing.Rise + (from line in Enumerable.Range(0, rack.Lines.Count)
                                        from post in Enumerable.Range(0, rack.CellCount + 1)
                                        where MezzanineRules.HasPost(rack, line, post) && MezzanineRules.FacesOf(rack.Lines[line].Kind).Any(face => HoldsAlong(rack, line, post, top, face))
                                        select MezzanineRules.HeightOf(MezzanineRules.FrameAt(rack, line, post), automatic)).DefaultIfEmpty(automatic).Min();
        }

        /// <summary>How far over a floor the upper edge of each rail is, from the lowest up: the separators, and the largueros.</summary>
        public static (IReadOnlyList<double> Separators, IReadOnlyList<double> Beams) EdgesOf(MezzanineRack rack, MezzanineGrid grid, int floor)
        {
            var walked = WalkedAt(rack, grid, floor);
            return (SeparatorYs(rack, grid, floor).Select(y => y + ReachOf(rack.Railing.Separator).Above - walked).ToList(), BeamYs(rack, grid, floor).Select(y => y + BeamEdge(rack, grid) - walked).ToList());
        }

        private static double WalkedAt(MezzanineRack rack, MezzanineGrid grid, int floor) => floor == Ground ? 0.0 : MezzanineRules.WalkedY(rack, grid, floor);

        private static double Closest(double y, double first, double pitch) => first + Math.Round((y - first) / pitch, MidpointRounding.AwayFromZero) * pitch;

        // The lowest hole whose piece clears the floor, the one whose upper edge is closest to the top asked, and the ones closest to an even split between them.
        private static IReadOnlyList<double> Levels(int count, double walked, double top, double first, double pitch, double below, double above)
        {
            if (count == 0) return Array.Empty<double>();
            var lowest = first + Math.Max(0.0, Math.Ceiling((walked + below - first) / pitch - 1e-9)) * pitch;
            var highest = Math.Max(lowest, Closest(walked + top - above, first, pitch));
            return count == 1 ? new[] { highest } : Enumerable.Range(0, count).Select(rail => Closest(lowest + (highest - lowest) * rail / (count - 1), first, pitch)).ToList();
        }

        // ------------------------------------------------------------------ what is wrong

        /// <summary>What keeps the rails from being drawn: they do not fit one over another, they reach the next floor, or the posts of the last one are too short.</summary>
        internal static IEnumerable<string> ErrorsOf(MezzanineAssembly assembly)
        {
            var (rack, grid) = (assembly.Rack, assembly.Grid);
            if (!Has(rack)) yield break;
            var (below, above) = ReachOf(rack.Railing.Separator);
            var top = rack.FloorCount - 1;
            foreach (var (name, height, reach, ys, has) in new (string, double, double, Func<int, IReadOnlyList<double>>, Func<int, bool>)[]
                     {
                         ("separadores", below + above, above, assembly.RailSeparatorYs, floor => floor != Ground && Enumerable.Range(1, rack.Lines.Count).Any(aisle => AislePosts(rack, aisle, floor).Count > 0)),
                         ("largueros", BeamBelow + BeamAbove, BeamAbove, assembly.RailBeamYs, floor => AlongAt(rack, floor).Any()),
                     })
            {
                var floors = Enumerable.Range(Ground, rack.FloorCount + 1).Where(has).ToList();
                var crowded = floors.Where(floor => IsCrowded(ys(floor), WalkedAt(rack, grid, floor), height, reach)).ToList();
                foreach (var same in crowded.GroupBy(floor => AskedOf(LevelAt(rack, floor), name)))
                    yield return "Barandal " + NameOf(same.ToList()) + ": " + same.Key;
                foreach (var floor in floors.Except(crowded).Where(floor => floor < top))
                    if (ys(floor).LastOrDefault() + reach > MezzanineRules.FloorY(rack, grid, floor + 1) - BeamBelow)
                        yield return "Barandal " + NameOf(new[] { floor }) + ": " + (IsBracing(LevelAt(rack, floor), name) ? AskedOf(LevelAt(rack, floor), name)
                            : "los " + name + " llegan hasta el larguero del Piso " + (floor + 2) + ". Baja su altura.");
            }

            // Over the last floor the rails hang from what the posts rise.
            var needed = 0.0;
            var (beams, separators) = (assembly.RailBeamYs(top).LastOrDefault() + BeamAbove, assembly.RailSeparatorYs(top).LastOrDefault() + above);
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                    {
                        if (!MezzanineRules.HasPost(rack, line, post)) continue;
                        var highest = Math.Max(HoldsAlong(rack, line, post, top, face) ? beams : 0.0, HoldsAcross(rack, line, post, top, face) ? separators : 0.0);
                        needed = Math.Max(needed, highest - MezzanineRules.HeightOf(MezzanineRules.FrameAt(rack, line, post), assembly.Height));
                    }

            if (needed > rack.Railing.Rise + 1e-6)
                yield return "Barandal: en el último piso los postes deben subir al menos " + MezzanineNumbers.Plain(Math.Ceiling(needed)) + " in sobre la cabecera para llevar sus separadores y largueros.";
        }

        // One over another with no room between them, or over more than the ones a railing can have. The lowest of the ones that brace may also be on the floor.
        private static bool IsCrowded(IReadOnlyList<double> ys, double walked, double height, double reach) =>
            ys.Count > MaxRails || (ys.Count > 0 && ys[0] - (height - reach) < walked - 1e-6) || ys.Zip(ys.Skip(1), (one, next) => next - one).Any(apart => apart < height - 1e-6);

        private static bool IsBracing(MezzanineRailLevel level, string name) => name == "largueros" && level.BeamsBy == MezzanineRailBeams.Bracing;

        private static string AskedOf(MezzanineRailLevel level, string name) => IsBracing(level, name)
            ? "los largueros no caben con un claro de " + MezzanineNumbers.Plain(level.Clear) + " in. Súbelo."
            : "no caben " + (name == "largueros" ? level.Beams : level.Separators) + " " + name + " hasta " + MezzanineNumbers.Plain(level.Top) + " in del piso. Pon menos o súbelo.";

        // «del Piso 2», «de los Pisos 1 a 3», «de la planta baja y los Pisos 1 a 3».
        private static string NameOf(IReadOnlyList<int> floors)
        {
            var over = floors.Where(floor => floor != Ground).ToList();
            var text = over.Count == 0 ? string.Empty : over.Count == 1 ? "Piso " + (over[0] + 1) : "Pisos " + MezzanineRules.CellsText(over);
            return floors[0] != Ground ? (over.Count == 1 ? "del " : "de los ") + text : "de la planta baja" + (over.Count == 0 ? string.Empty : (over.Count == 1 ? " y del " : " y de los ") + text);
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
