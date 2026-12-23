using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>Where two pieces of a frame meet, hole in front of hole.</summary>
    public enum SteelFramePlane
    {
        /// <summary>The side of the column a plate, or the angles, of the beam come to.</summary>
        Face = 0,

        /// <summary>The bottom of the beam, on what holds it at the side of the column.</summary>
        Bottom,

        /// <summary>The top of the beam, under the plate over it.</summary>
        Top,

        /// <summary>The web of the beam, against a plate of the column.</summary>
        Web,

        /// <summary>The cap of the column, under the beam that goes over it.</summary>
        Cap,
    }

    /// <summary>
    /// A hole where two pieces of a frame meet. On the side of the column it is so far down from the top of the beam (<see cref="Along"/>) and to the front (<see cref="Across"/>); on the
    /// flanges, so far out of the column and to the front; on the web, so far out and down from the top of the beam; and on the cap, so far from the axis of the column, to where the beam
    /// goes, and to the front.
    /// </summary>
    public sealed record SteelFrameHole(double Along, double Across, double SizeAlong, double SizeAcross)
    {
        public double Diameter => Math.Min(SizeAlong, SizeAcross);

        /// <summary>A bolt goes through both: they are of the same bolt and one is in front of the other, as far as a slot does not give them more.</summary>
        internal bool Meets(SteelFrameHole other) => Math.Abs(Diameter - other.Diameter) <= 0.01 + 1e-9
            && Math.Abs(Along - other.Along) <= Near + (SizeAlong - Diameter + other.SizeAlong - other.Diameter) / 2 + 1e-9 && Math.Abs(Across - other.Across) <= Near + (SizeAcross - Diameter + other.SizeAcross - other.Diameter) / 2 + 1e-9;

        // Half of what a hole is larger than its bolt.
        internal const double Near = 0.0625;
    }

    /// <summary>What a beam has at one of its ends for a joint, as if it were its left one, to be put at the same end or at the other one, of it or of another beam.</summary>
    internal sealed record SteelFrameBeamEnd(SteelBeamEnd End)
    {
        public IReadOnlyList<SteelBeamGusset> Gussets { get; init; } = Array.Empty<SteelBeamGusset>();

        public IReadOnlyList<SteelBeamHoleGroup> Holes { get; init; } = Array.Empty<SteelBeamHoleGroup>();

        public IReadOnlyList<SteelBeamStiffener> Stiffeners { get; init; } = Array.Empty<SteelBeamStiffener>();
    }

    /// <summary>
    /// I-88 (ADR-0087): what a beam has at an end for the column there. Its plate or its angles say it themselves; its holes are the ones nearest to the tip, for they are written as any
    /// other group of the beam.
    /// </summary>
    internal static class SteelFrameEnds
    {
        /// <summary>How far from its tip the first hole of a joint is, at the side of a column and over it, where the beam may go past it.</summary>
        internal const double MostAtSide = 16, MostOver = 48;

        // Two groups so near of each other are of the same joint.
        private const double Together = 4.5;

        /// <summary>A hole from the front to the back.</summary>
        internal static bool IsWeb(SteelBeamPlacedGroupHole hole) => !hole.IsVertical;

        internal static bool IsBottom(SteelBeamParts beam, SteelBeamPlacedGroupHole hole) => hole.IsVertical && hole.Through.MinY <= -beam.Section.Height + 1e-6;

        internal static bool IsTop(SteelBeamPlacedGroupHole hole) => hole.IsVertical && hole.Through.MaxY >= -1e-6;

        /// <summary>The holes of the groups of the beam on that plane, seen from an end: how far from its tip and where across. The two walls of a tube are one.</summary>
        internal static IReadOnlyList<(SteelBeamPlacedGroupHole Hole, SteelFrameHole Place)> HolesOf(SteelBeamParts beam, bool isRight, SteelFramePlane plane) => beam.GroupHoles
            .Where(hole => plane == SteelFramePlane.Web ? IsWeb(hole) : plane == SteelFramePlane.Top ? IsTop(hole) : IsBottom(beam, hole))
            .Select(hole => (Hole: hole, Place: new SteelFrameHole(beam.FromFace(isRight, hole.X), plane == SteelFramePlane.Web ? -hole.Middle : hole.Middle, hole.Length, hole.Height)))
            .Where(one => one.Place.Along > 0 && one.Place.Along < beam.Beam.Length / 2)
            .GroupBy(one => (Math.Round(one.Place.Along, 4), Math.Round(one.Place.Across, 4))).Select(same => same.First()).OrderBy(one => one.Place.Along).ThenBy(one => one.Place.Across).ToArray();

        /// <summary>The ones of a joint: the group nearest to the tip, and what goes on from it. None when the first is too far.</summary>
        internal static IReadOnlyList<(SteelBeamPlacedGroupHole Hole, SteelFrameHole Place)> JointOf(SteelBeamParts beam, bool isRight, SteelFramePlane plane, double most)
        {
            var holes = HolesOf(beam, isRight, plane);
            if (holes.Count == 0 || holes[0].Place.Along > most) return Array.Empty<(SteelBeamPlacedGroupHole, SteelFrameHole)>();
            double Length(int group) => beam.Beam.Content.HoleGroups[group] is { Columns: > 1 } one ? (one.Columns - 1) * one.ColumnSpacing : 0;
            var end = holes[0].Place.Along + Length(holes[0].Hole.Group);
            foreach (var one in holes)
                if (one.Place.Along > end + 1e-6 && one.Place.Along <= end + Together) end = one.Place.Along + Length(one.Hole.Group);
            return holes.Where(one => one.Place.Along <= end + 1e-6).ToArray();
        }

        /// <summary>What the beam is made for at that end, whatever the column has: its plate or its angles say it, and with none of them the flanges its holes are in, and how many rows they have.</summary>
        internal static SteelFrameUnion UnionOf(SteelBeamParts beam, bool isRight)
        {
            var kind = beam.EndAt(isRight).Kind;
            if (kind != SteelBeamEndKind.None) return kind == SteelBeamEndKind.BearingPlate ? SteelFrameUnion.Over : SteelFrameUnion.Face;
            var side = AtSideOf(beam, isRight);
            return side != SteelFrameUnion.Flanges && JointOf(beam, isRight, SteelFramePlane.Bottom, MostOver).Select(one => Math.Round(one.Place.Along, 3)).Distinct().Count() > 1 ? SteelFrameUnion.Over : side;
        }

        /// <summary>What the holes near its tip are for, if the beam comes to the side of the column. The ones of two plates on its flanges are one over the other; others are of something else.</summary>
        internal static SteelFrameUnion AtSideOf(SteelBeamParts beam, bool isRight)
        {
            double? First(SteelFramePlane plane) => JointOf(beam, isRight, plane, MostAtSide).Select(one => (double?)one.Place.Along).FirstOrDefault();
            if (First(SteelFramePlane.Bottom) is double bottom) return First(SteelFramePlane.Top) is double top && Math.Abs(top - bottom) < 1 ? SteelFrameUnion.Flanges : SteelFrameUnion.Rest;
            return First(SteelFramePlane.Web) != null ? SteelFrameUnion.Web : SteelFrameUnion.None;
        }

        /// <summary>The planes of the beam where the holes of a joint are.</summary>
        internal static IReadOnlyList<SteelFramePlane> PlanesOf(SteelFrameUnion union) => union switch
        {
            SteelFrameUnion.Rest or SteelFrameUnion.Over => new[] { SteelFramePlane.Bottom },
            SteelFrameUnion.Web => new[] { SteelFramePlane.Web },
            SteelFrameUnion.Flanges => OfBeam,
            _ => Array.Empty<SteelFramePlane>(),
        };

        /// <summary>The planes a group of the beam makes its holes in.</summary>
        internal static IReadOnlyList<SteelFramePlane> PlanesOf(SteelBeamHolePlace place) => place switch
        {
            SteelBeamHolePlace.Web => new[] { SteelFramePlane.Web },
            SteelBeamHolePlace.TopFlange => new[] { SteelFramePlane.Top },
            SteelBeamHolePlace.BottomFlange => new[] { SteelFramePlane.Bottom },
            _ => new[] { SteelFramePlane.Bottom, SteelFramePlane.Top },
        };

        private static readonly SteelFramePlane[] OfBeam = { SteelFramePlane.Bottom, SteelFramePlane.Top, SteelFramePlane.Web };

        /// <summary>
        /// The beam goes over the column: when it is made for that, unless its holes may be of something else, like what hangs from it, and the column has a place for it at its side and none
        /// over it; and, when it is made for nothing, when the column has no place for it at its side and has holes on its cap.
        /// </summary>
        internal static bool IsOver(SteelBeamParts beam, SteelColumnContent column, bool isRight)
        {
            var union = UnionOf(beam, isRight);
            var arrival = SteelFrameParts.ArrivalOf(column) is int at ? column.Arrivals[at] : null;
            if (union == SteelFrameUnion.Over)
            {
                if (arrival == null || column.Cap?.Holes != null || beam.EndAt(isRight).Kind != SteelBeamEndKind.None) return true;
                var first = JointOf(beam, isRight, SteelFramePlane.Bottom, MostOver)[0].Place.Along;
                return first <= MostAtSide && arrival switch
                {
                    { Seat: { } seat } => first + SteelColumns.SteelColumnParts.BeamRoom > seat.FromColumn + 1.5,
                    { Bracket: { } bracket } => first + SteelColumns.SteelColumnParts.BeamRoom > bracket.Reach,
                    { Tab: not null } => JointOf(beam, isRight, SteelFramePlane.Web, MostAtSide).Count == 0,
                    _ => true,
                };
            }

            if (arrival != null || column.Cap?.Holes is not { } holes) return false;
            return union == SteelFrameUnion.None || union == SteelFrameUnion.Rest && (column.Cap.BeamRunsDeep ? holes.Deep : holes.Across) == 1;
        }

        /// <summary>From the tip of the beam to the middle of what it rests on a column with; null when it has nothing for it.</summary>
        internal static double? MiddleOf(SteelBeamParts beam, bool isRight)
        {
            if (beam.PlateAt(isRight) is { } plate)
                return plate.Holes.Count > 0 ? Middle(plate.Holes.Select(hole => beam.FromFace(isRight, hole.X))) : beam.FromFace(isRight, (plate.Box.MinX + plate.Box.MaxX) / 2);
            var holes = JointOf(beam, isRight, SteelFramePlane.Bottom, MostOver);
            return holes.Count > 0 ? Middle(holes.Select(one => one.Place.Along)) : null;
        }

        internal static double Middle(IEnumerable<double> values) => values.ToArray() is var all ? (all.Min() + all.Max()) / 2 : 0;

        /// <summary>What the plate under the beam puts between it and the cap of the column.</summary>
        internal static double BearingOf(SteelBeamParts beam, bool isRight) => beam.PlateAt(isRight) is { Kind: SteelBeamEndKind.BearingPlate } plate ? plate.Plate.Thickness : 0;

        /// <summary>What the beam has for a joint is the same at its two ends.</summary>
        internal static bool AreEqual(SteelBeamParts beam, bool isOver)
        {
            var (one, other) = (Take(beam, false, isOver), Take(beam, true, isOver));
            return Equals(one.End, other.End) && one.Gussets.SequenceEqual(other.Gussets) && PlacesOf(false).SequenceEqual(PlacesOf(true)) && one.Stiffeners.SequenceEqual(other.Stiffeners);

            // The same holes may be written in another way.
            IEnumerable<(SteelFramePlane, SteelFrameHole)> PlacesOf(bool isRight) => OfBeam.SelectMany(plane =>
                JointOf(beam, isRight, plane, isOver ? MostOver : MostAtSide).Select(one => (plane, new SteelFrameHole(Math.Round(one.Place.Along, 4), Math.Round(one.Place.Across, 4), one.Place.SizeAlong, one.Place.SizeAcross))));
        }

        // The groups of the beam that are only of the joint of that end, on those planes.
        private static IReadOnlyList<int> GroupsOf(SteelBeamParts beam, bool isRight, bool isOver, IReadOnlyList<SteelFramePlane> planes)
        {
            if (beam.EndAt(isRight).Kind != SteelBeamEndKind.None) return Array.Empty<int>(); // its plate, or its angles, are the joint
            var places = planes.SelectMany(plane => JointOf(beam, isRight, plane, isOver ? MostOver : MostAtSide)).Select(one => one.Hole).ToArray();
            var last = places.Select(hole => beam.FromFace(isRight, hole.X)).DefaultIfEmpty(0).Max() + 1e-6;
            return places.Select(hole => hole.Group).Distinct().Where(group => beam.GroupHoles.Where(hole => hole.Group == group).All(hole => beam.FromFace(isRight, hole.X) <= last)).ToArray();
        }

        // The stiffeners over a column: the first group of that end, over where the beam rests.
        private static IReadOnlyList<int> StiffenersOf(SteelBeamParts beam, bool isRight, bool isOver) => !isOver || MiddleOf(beam, isRight) is not double middle ? Array.Empty<int>()
            : beam.Stiffeners.GroupBy(one => one.Group).Where(group => group.All(one => Math.Abs(beam.FromFace(isRight, one.X) - middle) <= MostAtSide)).Select(group => group.Key).ToArray();

        private static bool IsAt(SteelBeamGusset gusset, bool isRight) => gusset.Ends == SteelBeamGussetEnds.Both || (gusset.Ends == SteelBeamGussetEnds.Right) == isRight;

        /// <summary>What the beam has at that end for its joint.</summary>
        internal static SteelFrameBeamEnd Take(SteelBeamParts beam, bool isRight, bool isOver)
        {
            var content = beam.Beam.Content;
            return new SteelFrameBeamEnd(beam.EndAt(isRight))
            {
                Gussets = content.Gussets.Where(gusset => IsAt(gusset, isRight)).Select(gusset => gusset with { Ends = SteelBeamGussetEnds.Left }).ToArray(),
                Holes = GroupsOf(beam, isRight, isOver, OfBeam).Select(at => content.HoleGroups[at] with { From = SteelBeamFrom.LeftEnd, At = At(at) }).ToArray(),
                Stiffeners = StiffenersOf(beam, isRight, isOver).Select(at => content.Stiffeners[at] with { From = SteelBeamFrom.LeftEnd, At = Math.Round(beam.Stiffeners.Where(one => one.Group == at).Min(one => beam.FromFace(isRight, one.X)), 6) }).ToArray(),
            };

            double At(int group) => Math.Round(beam.GroupHoles.Where(hole => hole.Group == group).Min(hole => beam.FromFace(isRight, hole.X)), 6);
        }

        /// <summary>
        /// The beam with that at an end, instead of what it had there for its joint, whose holes were on those planes; its copes stay, and so does everything else it has.
        /// </summary>
        internal static SteelBeamContent Put(SteelBeamParts beam, bool isRight, bool isOver, SteelFrameBeamEnd end, IReadOnlyList<SteelFramePlane> planes)
        {
            var (content, holes, stiffeners) = (beam.Beam.Content, GroupsOf(beam, isRight, isOver, planes), StiffenersOf(beam, isRight, isOver));
            var (from, ends) = (isRight ? SteelBeamFrom.RightEnd : SteelBeamFrom.LeftEnd, isRight ? SteelBeamGussetEnds.Right : SteelBeamGussetEnds.Left);
            var had = beam.EndAt(isRight);
            var changed = had with { Kind = end.End.Kind, Plate = end.End.Plate, Angles = end.End.Angles };
            // One that was at both ends stays at the other one.
            var gussets = content.Gussets.Where(gusset => !IsAt(gusset, isRight) || gusset.Ends == SteelBeamGussetEnds.Both)
                .Select(gusset => gusset.Ends == SteelBeamGussetEnds.Both ? gusset with { Ends = isRight ? SteelBeamGussetEnds.Left : SteelBeamGussetEnds.Right } : gusset).Concat(end.Gussets.Select(gusset => gusset with { Ends = ends }));
            return (isRight ? content with { Right = changed } : content with { Left = changed }) with
            {
                Gussets = Joined(gussets.ToArray()),
                HoleGroups = content.HoleGroups.Where((_, at) => !holes.Contains(at)).Concat(end.Holes.Select(group => group with { From = from })).ToArray(),
                Stiffeners = content.Stiffeners.Where((_, at) => !stiffeners.Contains(at)).Concat(end.Stiffeners.Select(one => one with { From = from })).ToArray(),
            };
        }

        // The same gussets at both ends are one group.
        private static IReadOnlyList<SteelBeamGusset> Joined(IReadOnlyList<SteelBeamGusset> gussets)
        {
            var all = gussets.ToList();
            for (var one = 0; one < all.Count; one++)
                for (var other = all.Count - 1; other > one; other--)
                    if (all[one].Ends != SteelBeamGussetEnds.Both && all[other].Ends != SteelBeamGussetEnds.Both && all[one].Ends != all[other].Ends && all[one] == all[other] with { Ends = all[one].Ends })
                    {
                        all[one] = all[one] with { Ends = SteelBeamGussetEnds.Both };
                        all.RemoveAt(other);
                    }

            return all;
        }
    }
}
