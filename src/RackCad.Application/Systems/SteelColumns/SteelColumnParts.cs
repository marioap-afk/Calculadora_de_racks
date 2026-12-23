using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>What the table 14-2 of the AISC manual (15th edition) gives an anchor: the largest hole of the plate, and the side and the thickness of its washer.</summary>
    public sealed record SteelColumnAnchorSize(double Diameter, double Hole, double Washer, double WasherThickness)
    {
        public static IReadOnlyList<SteelColumnAnchorSize> All { get; } = new[]
        {
            new SteelColumnAnchorSize(0.75, 1.3125, 2, 0.25), new SteelColumnAnchorSize(0.875, 1.5625, 2.5, 0.3125), new SteelColumnAnchorSize(1, 1.875, 3, 0.375),
            new SteelColumnAnchorSize(1.25, 2.125, 3.5, 0.5), new SteelColumnAnchorSize(1.5, 2.375, 4, 0.5), new SteelColumnAnchorSize(1.75, 2.875, 4.5, 0.625),
            new SteelColumnAnchorSize(2, 3.25, 5, 0.75), new SteelColumnAnchorSize(2.5, 3.75, 5.5, 0.875),
        };

        /// <summary>The one of that diameter; null when the table does not have it.</summary>
        public static SteelColumnAnchorSize Of(double diameter) => All.FirstOrDefault(size => Math.Abs(size.Diameter - diameter) < 1e-6);
    }

    /// <summary>An anchor, or a hole of the cap, in its place, with its number: from the left to the right, and in each row from the back to the front.</summary>
    public sealed record SteelColumnPlacedHole(int Number, double X, double Z);

    /// <summary>One gusset in its place: the side it stands on, with its surface where the gusset starts, and how far to the right of it.</summary>
    public sealed record SteelColumnPlacedGusset(int Group, SteelColumnRoom Room, double Across)
    {
        /// <summary>What it takes of the base plate, or of the cap.</summary>
        public SteelColumnBox Foot(SteelColumnGusset gusset)
        {
            var (one, other) = (Room.At(Room.Offset, Across - gusset.Thickness / 2), Room.At(Room.Offset + gusset.Along, Across + gusset.Thickness / 2));
            return new SteelColumnBox(SteelBeamSectionPart.Web, Math.Min(one.X, other.X), Math.Max(one.X, other.X), Math.Min(one.Z, other.Z), Math.Max(one.Z, other.Z));
        }
    }

    /// <summary>A hole of the section: the side it is seen from, how far to the right of it, its height from the ground, and how wide and tall it is.</summary>
    public sealed record SteelColumnFaceHole(SteelColumnRoom Room, double Across, double Y, double Width, double Height);

    /// <summary>One hole of a group.</summary>
    public sealed record SteelColumnGroupHole(int Group, SteelColumnFaceHole Hole);

    /// <summary>One stiffener in its place: its group, the height of its middle and the face of the web it is against.</summary>
    public sealed record SteelColumnPlacedStiffener(int Group, double Y, SteelColumnRoom Room);

    /// <summary>
    /// A beam at the column: the side it comes to, its own pieces, the height of its top and its bottom, what what receives it takes up and down, and the holes it asks for in the
    /// section.
    /// </summary>
    public sealed record SteelColumnPlacedArrival(int Index, SteelColumnArrival Arrival, SteelColumnRoom Room, SteelBeamParts Beam, double Top)
    {
        public double Bottom => Top - Beam.Section.Height;

        public double From { get; init; }

        public double To { get; init; }

        public IReadOnlyList<SteelColumnFaceHole> Holes { get; init; } = Array.Empty<SteelColumnFaceHole>();

        /// <summary>Of a seat: the leg against the column, the one the beam rests on, and their thickness; null when the catalog does not have the angle.</summary>
        public (double Up, double Out, double Thickness)? Legs { get; init; }

        /// <summary>From the middle of a beam to the right of its side: a beam that arrives with its left end is seen with its front at the left.</summary>
        public double Across(double z) => Room.Middle + (Arrival.AtRightEnd ? z : -z);

        /// <summary>How high the top of the plate of a tab is.</summary>
        public double TabTop => Top - (Arrival.Tab?.Top ?? (Beam.Section.Height - (Arrival.Tab?.Height ?? 0)) / 2);

        /// <summary>The web of the beam lies down: there is nothing upright in the middle of it.</summary>
        public bool IsBeamLying => Beam.Section.TakesStiffeners && !Beam.Section.IsUpright;

        /// <summary>The face of the beam the plate of a tab is against: the one of its web or, in a beam that lies down, the outer one of its flange.</summary>
        public double WebSide => (IsBeamLying ? Beam.Section.Boxes : Beam.Section.WebBoxes).Max(box => Math.Max(Across(box.MinZ), Across(box.MaxZ)));
    }

    /// <summary>A point of the column: X to the right, Y up and Z to the front.</summary>
    public readonly record struct SteelPoint(double X, double Y, double Z)
    {
        public static SteelPoint operator +(SteelPoint one, SteelPoint other) => new SteelPoint(one.X + other.X, one.Y + other.Y, one.Z + other.Z);

        public static SteelPoint operator -(SteelPoint one, SteelPoint other) => new SteelPoint(one.X - other.X, one.Y - other.Y, one.Z - other.Z);

        public static SteelPoint operator *(SteelPoint one, double by) => new SteelPoint(one.X * by, one.Y * by, one.Z * by);

        public double Dot(SteelPoint other) => X * other.X + Y * other.Y + Z * other.Z;

        public SteelPoint Cross(SteelPoint other) => new SteelPoint(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

        public SteelPoint Unit() => Math.Sqrt(Dot(this)) is var length && length > 1e-12 ? this * (1 / length) : this;
    }

    /// <summary>What a piece of the column is.</summary>
    public enum SteelColumnPieceKind
    {
        Profile = 0,
        BasePlate,
        Grout,
        Washer,
        Nut,
        Rod,
        Gusset,
        Cap,
        Seat,
        SeatStiffener,
        TopAngle,
        Tab,
        Bracket,
        Rib,
        Stiffener,

        /// <summary>A beam that arrives: the page shows it, and nothing draws nor counts it with the column.</summary>
        Beam,

        /// <summary>Of the beam of a frame: a plate or an angle of its ends.</summary>
        Plate,

        /// <summary>What fills the room between a beam and the plate over it: it is seen where its beam is, and not counted.</summary>
        Shim,

        /// <summary>A plate welded to the column on a flange of the beam.</summary>
        FlangePlate,

        /// <summary>A gusset under the cap.</summary>
        CapGusset,
    }

    /// <summary>What a proposal does with a piece, or with a hole (I-88, D-82): only the pictures that compare two of them say it.</summary>
    public enum SteelColumnMark
    {
        None = 0,

        /// <summary>It would be there.</summary>
        New,

        /// <summary>It is there and would not be, or would be somewhere else.</summary>
        Gone,
    }

    /// <summary>
    /// A hole through a piece: the middle of it on one of its faces, to where that face looks, its width, its height and how deep it goes. In a plate that lies down its width is from
    /// left to right and its height from back to front.
    /// </summary>
    public sealed record SteelColumnDrill(SteelPoint Middle, SteelPoint Out, double Width, double Height, double Depth)
    {
        public SteelColumnMark Mark { get; init; }

        /// <summary>To where its height goes.</summary>
        internal SteelPoint Tall => Math.Abs(Out.Y) > 0.5 ? new SteelPoint(0, 0, 1) : new SteelPoint(0, 1, 0);

        /// <summary>To where its width goes.</summary>
        internal SteelPoint Wide => Tall.Cross(Out);
    }

    /// <summary>
    /// A solid of the column: a flat outline carried along a vector. <see cref="Of"/> is the group or the beam it is of. An angle is two of them with the same <see cref="Body"/>:
    /// where they join there is no line. A bar is round, with that <see cref="Radius"/>.
    /// </summary>
    public sealed record SteelColumnPiece(SteelColumnPieceKind Kind, int Of, int Body, IReadOnlyList<SteelPoint> Base, SteelPoint Along)
    {
        public IReadOnlyList<SteelColumnDrill> Drills { get; init; } = Array.Empty<SteelColumnDrill>();

        public double Radius { get; init; }

        public SteelColumnMark Mark { get; init; }
    }

    /// <summary>
    /// I-88 (ADR-0086): every piece of a column in its place, worked out once. The views, the three-dimensional pictures, the BOM and the notices read it, so none can say another
    /// measure. It places whatever the column says: <see cref="SteelColumnRules"/> says what is wrong with it.
    /// </summary>
    public sealed class SteelColumnParts
    {
        /// <summary>The angle over a beam on a seat (AISC suggests L4X4X1/4), and the length it is cut to, unless the flange is narrower.</summary>
        internal const double TopAngleLeg = 4, TopAngleThickness = 0.25;

        public const string TopAngleName = "L4X4X1/4";

        /// <summary>What a beam that is not against the column stays short of it.</summary>
        internal const double BeamRoom = 0.5;

        private readonly StructuralSectionCatalog _catalog;
        private int _bodies;

        private SteelColumnParts(SteelColumn column, SteelColumnSection section, StructuralSectionCatalog catalog)
        {
            _catalog = catalog;
            Column = column;
            Section = section;
            var content = column.Content;
            ProfileStart = content.Base?.Thickness ?? 0;
            ProfileEnd = column.Height - (content.Cap?.Thickness ?? 0);
            AnchorSize = content.Base == null ? null : SteelColumnAnchorSize.Of(content.Base.AnchorDiameter);
            Anchors = AnchorsOf(content.Base);
            Gussets = content.Gussets.SelectMany(GussetsOf).ToArray();
            CapHoles = CapHolesOf(content.Cap);
            Arrivals = content.Arrivals.Select(ArrivalOf).Where(arrival => arrival != null).ToArray();
            Stiffeners = section.TakesStiffeners ? content.Stiffeners.SelectMany(StiffenersOf).ToArray() : Array.Empty<SteelColumnPlacedStiffener>();
            GroupHoles = content.HoleGroups.SelectMany(HolesOf).ToArray();
            Pieces = PiecesOf().ToArray();
        }

        /// <summary>The pieces of that column, or null when the catalog does not have its section.</summary>
        public static SteelColumnParts Of(SteelColumn column, StructuralSectionCatalog catalog) =>
            SteelColumnSection.Of(column?.Content, catalog) is { } section ? new SteelColumnParts(column, section, catalog) : null;

        public SteelColumn Column { get; }

        public SteelColumnSection Section { get; }

        /// <summary>Where the section starts and ends: over the base plate and under the cap.</summary>
        public double ProfileStart { get; }

        public double ProfileEnd { get; }

        /// <summary>What the section is cut to.</summary>
        public double CutLength => ProfileEnd - ProfileStart;

        /// <summary>What the table gives the anchor of the base plate; null without one, or when it is not of the table.</summary>
        public SteelColumnAnchorSize AnchorSize { get; }

        /// <summary>The hole of the base plate for an anchor.</summary>
        public double AnchorHole => Column.Content.Base?.HoleDiameter ?? AnchorSize?.Hole ?? 0;

        public IReadOnlyList<SteelColumnPlacedHole> Anchors { get; }

        public IReadOnlyList<SteelColumnPlacedGusset> Gussets { get; }

        public IReadOnlyList<SteelColumnPlacedHole> CapHoles { get; }

        /// <summary>The beams that arrive; one whose section the catalog does not have is not here.</summary>
        public IReadOnlyList<SteelColumnPlacedArrival> Arrivals { get; }

        public IReadOnlyList<SteelColumnPlacedStiffener> Stiffeners { get; }

        public IReadOnlyList<SteelColumnGroupHole> GroupHoles { get; }

        /// <summary>Every solid of the column, and the beams that arrive as <see cref="SteelColumnPieceKind.Beam"/>.</summary>
        public IReadOnlyList<SteelColumnPiece> Pieces { get; }

        /// <summary>A height from the ground, of one measured from there or from the top.</summary>
        public double HeightOf(SteelColumnFrom from, double at) => from == SteelColumnFrom.Bottom ? at : Column.Height - at;

        public SteelColumnPlacedArrival ArrivalAt(int index) => Arrivals.FirstOrDefault(arrival => arrival.Index == index);

        /// <summary>
        /// The heights of the middle of the stiffeners of a group: one, or two, where the beam in front of them pushes and pulls. In a column that ends there the cap does the work of the
        /// upper ones, which are not there.
        /// </summary>
        public IReadOnlyList<double> HeightsOf(SteelColumnStiffener stiffener)
        {
            if (stiffener.Arrival is not int index) return new[] { HeightOf(stiffener.From, stiffener.At) };
            if (ArrivalAt(index) is not { } arrival) return Array.Empty<double>();
            var (upper, lower) = (PushOf(arrival, true), PushOf(arrival, false));
            var isCapThere = Column.Content.Cap != null && upper + stiffener.Thickness / 2 > ProfileEnd + 1e-6 && upper <= Column.Height + 1e-6;
            return isCapThere ? new[] { lower } : new[] { upper, lower };
        }

        // In front of the flange of the beam; or, with a gusset closed by a plate, of that plate where it meets the end plate, which takes the push of the flange there. The plates of the
        // flanges take it themselves.
        internal static double PushOf(SteelColumnPlacedArrival arrival, bool isAbove)
        {
            if (arrival.Arrival.Kind == SteelColumnArrivalKind.FlangePlates && arrival.Arrival.FlangePlates is { } plates)
                return isAbove ? arrival.Top + plates.Shim + plates.Thickness / 2 : arrival.Bottom - plates.Thickness / 2;
            if (arrival.Arrival.Kind == SteelColumnArrivalKind.BeamPlate && arrival.Beam.GussetPlates.FirstOrDefault(plate => plate.IsRight == arrival.Arrival.AtRightEnd && plate.IsAbove == isAbove) is { } haunch)
                return arrival.Top + (haunch.Outline[0].Y + haunch.Outline[3].Y) / 2;
            var half = arrival.Beam.Section.FlangeThickness / 2;
            return isAbove ? arrival.Top - half : arrival.Bottom + half;
        }

        /// <summary>A stiffener goes up to the edge of the flange, to the eighth below, and from flange to flange.</summary>
        public double StiffenerWidth => Math.Floor(Section.Outstand * 8 + 1e-6) / 8;

        public double StiffenerLength => Math.Round(Section.Clear, 4);

        /// <summary>The largest cut of its corners a stiffener takes, and a gusset.</summary>
        public double MostStiffenerClip => Math.Min(StiffenerWidth, StiffenerLength / 2) * 0.9;

        public static double MostClipOf(SteelColumnGusset gusset) => Math.Min(gusset.Along, gusset.Tall) * 0.9;

        /// <summary>The legs and the thickness of an angle of the catalog; null when it is not one.</summary>
        public (double Long, double Short, double Thickness)? LegsOf(string sectionId) =>
            !string.IsNullOrWhiteSpace(sectionId) && _catalog.TryGetById(sectionId, out var section) && section.Dimensions is AngleSectionDimensions { LongLeg: double longLeg, ShortLeg: double shortLeg, Thickness: double thickness }
                ? (longLeg, shortLeg, thickness) : null;

        public string NameOf(string sectionId) => sectionId != null && _catalog.TryGetById(sectionId, out var section) ? section.DisplayName : sectionId;

        /// <summary>The section of the beam that goes over the cap; null when it is not said or the catalog does not have it.</summary>
        public SteelBeamSection CapBeam => Column.Content.Cap?.BeamSectionId is { } id ? SteelBeamSection.Of(new SteelBeamContent { SectionId = id }, _catalog) : null;

        private IReadOnlyList<(int One, int Other)> _holeClashes;

        /// <summary>The groups of holes with one that is over another: of the same group, or of two of them (the first one has the lower number).</summary>
        internal IReadOnlyList<(int One, int Other)> HoleClashes => _holeClashes ??= HoleClashesOf();

        // By their heights, so each hole is only looked at with the ones by its side.
        private IReadOnlyList<(int One, int Other)> HoleClashesOf()
        {
            var clashes = new HashSet<(int, int)>();
            foreach (var piece in GroupHoles.GroupBy(one => one.Hole.Room.Box))
            {
                var holes = piece.Select(one => (one.Group, one.Hole.Y, one.Hole.Width, one.Hole.Height, At: one.Hole.Room.At(0, one.Hole.Across) is var at ? at.X + at.Z : 0)).OrderBy(hole => hole.Y - hole.Height / 2).ToArray();
                for (var one = 0; one < holes.Length; one++)
                    for (var other = one + 1; other < holes.Length && holes[other].Y - holes[other].Height / 2 < holes[one].Y + holes[one].Height / 2 - 1e-6; other++)
                    {
                        var (a, b) = (holes[one], holes[other]);
                        var groups = (Math.Min(a.Group, b.Group), Math.Max(a.Group, b.Group));
                        if (clashes.Contains(groups)) continue;
                        // A slotted hole is its middle line with a round end at each tip; a round one is only its middle.
                        var (up, across) = (Math.Max(0, Math.Abs(a.Y - b.Y) - (a.Height - a.Width + b.Height - b.Width) / 2), a.At - b.At);
                        if (Math.Sqrt(up * up + across * across) < (a.Width + b.Width) / 2 - 1e-6) clashes.Add(groups);
                    }
            }

            return clashes.OrderBy(pair => pair).ToArray();
        }

        // ------------------------------------------------------------------ the places

        private static IReadOnlyList<SteelColumnPlacedHole> AnchorsOf(SteelColumnBasePlate plate)
        {
            if (plate == null) return Array.Empty<SteelColumnPlacedHole>();
            double[] Line(int count, double size, double edge, double middle) =>
                count == 1 ? new[] { middle } : Enumerable.Range(0, Math.Max(0, count)).Select(at => middle - size / 2 + edge + at * (size - 2 * edge) / (count - 1)).ToArray();
            var (xs, zs) = (Line(plate.AnchorsAcross, plate.Width, plate.EdgeX, plate.MoveX), Line(plate.AnchorsDeep, plate.Depth, plate.EdgeZ, plate.MoveZ));
            return Numbered(xs.SelectMany((x, across) => zs.Where((_, deep) => !plate.OnlyAround || across == 0 || across == xs.Length - 1 || deep == 0 || deep == zs.Length - 1).Select(z => (x, z))));
        }

        private static IReadOnlyList<SteelColumnPlacedHole> CapHolesOf(SteelColumnCap cap)
        {
            if (cap?.Holes is not { } holes) return Array.Empty<SteelColumnPlacedHole>();
            return Numbered(Enumerable.Range(0, Math.Max(0, holes.Across)).SelectMany(across => Enumerable.Range(0, Math.Max(0, holes.Deep)).Select(deep =>
                (cap.MoveX + (across - (holes.Across - 1) / 2.0) * holes.SpacingX, cap.MoveZ + (deep - (holes.Deep - 1) / 2.0) * holes.SpacingZ))));
        }

        private static IReadOnlyList<SteelColumnPlacedHole> Numbered(IEnumerable<(double X, double Z)> places) => places.Select((place, at) => new SteelColumnPlacedHole(at + 1, place.X, place.Z)).ToArray();

        private IEnumerable<SteelColumnPlacedGusset> GussetsOf(SteelColumnGusset gusset, int group)
        {
            if (gusset.Place == SteelColumnPlace.FlangeTips)
            {
                if (!Section.HasTips) return Array.Empty<SteelColumnPlacedGusset>();
                var flange = (Section.Depth - Section.FlangeThickness) / 2;
                return Section.RoomsOf(SteelColumnPlace.OpenAndBehind).SelectMany(room => new[] { -flange, flange }.Select(across => new SteelColumnPlacedGusset(group, room with { Offset = Section.FlangeWidth / 2 }, across)));
            }

            return Section.RoomsOf(gusset.Place).SelectMany(room => Enumerable.Range(0, Math.Max(0, gusset.Count)).Select(at => new SteelColumnPlacedGusset(group, room, room.Middle + (at - (gusset.Count - 1) / 2.0) * gusset.Spacing)));
        }

        private SteelColumnPlacedArrival ArrivalOf(SteelColumnArrival arrival, int index)
        {
            if (SteelBeamParts.Of(new SteelBeam { Length = SteelBeamEditing.StartLength, Content = arrival.Beam }, _catalog) is not { } beam) return null;
            var placed = new SteelColumnPlacedArrival(index, arrival, Section.Room(arrival.Face), beam, HeightOf(arrival.From, arrival.At));
            SteelColumnFaceHole Hole(double across, double y, double diameter) => new SteelColumnFaceHole(placed.Room, across, y, diameter, diameter);
            switch (arrival.Kind)
            {
                case SteelColumnArrivalKind.BeamPlate:
                    if (beam.PlateAt(arrival.AtRightEnd) is not { Kind: SteelBeamEndKind.EndPlate } plate) return placed with { From = placed.Bottom, To = placed.Top };
                    return placed with
                    {
                        From = placed.Top + plate.Box.MinY, To = placed.Top + plate.Box.MaxY,
                        Holes = plate.Holes.Select(hole => Hole(placed.Across(hole.Z), placed.Top + hole.Y, plate.Plate.Holes.Diameter)).ToArray(),
                    };
                case SteelColumnArrivalKind.BeamAngles:
                    var angles = beam.AnglesAt(arrival.AtRightEnd).ToArray();
                    if (angles.Length == 0) return placed with { From = placed.Bottom, To = placed.Top };
                    return placed with
                    {
                        From = placed.Top + angles[0].MinY, To = placed.Top + angles[0].MaxY,
                        Holes = angles.SelectMany(angle => angle.Rows.Select(y => Hole(placed.Across(angle.OtherHoleZ), placed.Top + y, beam.EndAt(arrival.AtRightEnd).Angles.HoleDiameter))).ToArray(),
                    };
                case SteelColumnArrivalKind.ShearTab:
                    return placed with { From = placed.TabTop - (arrival.Tab?.Height ?? 0), To = placed.TabTop };
                case SteelColumnArrivalKind.Bracket:
                    return placed with
                    {
                        From = placed.Bottom - (arrival.Bracket?.Thickness ?? 0) - (arrival.Bracket?.RibHeight ?? 0), To = arrival.Bracket?.HasTopAngle == true ? placed.Top + TopAngleLeg : placed.Bottom,
                    };
                case SteelColumnArrivalKind.FlangePlates:
                    return placed with { From = placed.Bottom - (arrival.FlangePlates?.Thickness ?? 0), To = placed.Top + (arrival.FlangePlates?.Shim ?? 0) + (arrival.FlangePlates?.Thickness ?? 0) };
                default:
                    if (arrival.Seat is not { } seat || LegsOf(seat.SectionId) is not { } legs) return placed with { From = placed.Bottom, To = placed.Bottom };
                    var (up, out_) = seat.LongLegUp ? (legs.Long, legs.Short) : (legs.Short, legs.Long);
                    var rows = up >= 6 ? new[] { 2.25, up - 1.25 } : new[] { up - 1.5 };
                    return placed with
                    {
                        Legs = (up, out_, legs.Thickness), From = placed.Bottom - up, To = seat.HasTopAngle ? placed.Top + TopAngleLeg : placed.Bottom,
                        Holes = !seat.IsBolted ? Array.Empty<SteelColumnFaceHole>()
                            : rows.SelectMany(down => new[] { -1, 1 }.Select(side => Hole(placed.Room.Middle + side * (seat.Length / 2 - 1.25), placed.Bottom - down, seat.HoleDiameter))).ToArray(),
                    };
            }
        }

        private IEnumerable<SteelColumnPlacedStiffener> StiffenersOf(SteelColumnStiffener stiffener, int group)
        {
            var sides = Section.RoomsOf(SteelColumnPlace.OpenAndBehind).Where(room => Section.IsChannel ? room.Place == SteelColumnPlace.Open
                : stiffener.Sides == SteelColumnStiffenerSides.Both || room.Place == (stiffener.Sides == SteelColumnStiffenerSides.Open ? SteelColumnPlace.Open : SteelColumnPlace.Behind)).ToArray();
            return HeightsOf(stiffener).SelectMany(y => sides.Select(room => new SteelColumnPlacedStiffener(group, y, room)));
        }

        private IEnumerable<SteelColumnGroupHole> HolesOf(SteelColumnHoleGroup group, int index)
        {
            foreach (var room in Section.RoomsOf(group.Place))
                for (var time = 0; time < group.Count; time++)
                    for (var row = 0; row < group.Rows; row++)
                        for (var across = 0; across < group.Across; across++)
                            yield return new SteelColumnGroupHole(index, new SteelColumnFaceHole(room, room.Middle + (across - (group.Across - 1) / 2.0) * group.Gage,
                                HeightOf(group.From, group.At + time * group.Every + row * group.Pitch), group.Diameter, group.SlotLength ?? group.Diameter));
        }

        // ------------------------------------------------------------------ the solids

        private SteelColumnPiece Box(SteelColumnPieceKind kind, int of, int body, double x0, double x1, double y0, double y1, double z0, double z1, params SteelColumnDrill[] drills) =>
            new SteelColumnPiece(kind, of, body, new[] { new SteelPoint(x0, y0, z0), new SteelPoint(x1, y0, z0), new SteelPoint(x1, y0, z1), new SteelPoint(x0, y0, z1) }, new SteelPoint(0, y1 - y0, 0)) { Drills = drills };

        // A box on a side of the column: from there outwards, to its right and up.
        private SteelColumnPiece OnSide(SteelColumnRoom room, SteelColumnPieceKind kind, int of, int body, double n0, double n1, double t0, double t1, double y0, double y1, params SteelColumnDrill[] drills)
        {
            var (one, other) = (room.At(n0, t0), room.At(n1, t1));
            return Box(kind, of, body, Math.Min(one.X, other.X), Math.Max(one.X, other.X), y0, y1, Math.Min(one.Z, other.Z), Math.Max(one.Z, other.Z), drills);
        }

        // A plate standing out of a side: its outline by how far out and how high, and its thickness across.
        private static SteelColumnPiece Standing(SteelColumnRoom room, SteelColumnPieceKind kind, int of, int body, IEnumerable<(double Out, double Y)> outline, double t0, double t1)
        {
            SteelPoint On((double Out, double Y) point, double across) => room.At(point.Out, across) is var at ? new SteelPoint(at.X, point.Y, at.Z) : default;
            var points = outline.ToArray();
            return new SteelColumnPiece(kind, of, body, points.Select(point => On(point, t0)).ToArray(), On((0, 0), t1) - On((0, 0), t0));
        }

        private static readonly SteelPoint Up = new SteelPoint(0, 1, 0);

        private static SteelColumnDrill DownThrough(double x, double y, double z, double diameter, double depth) => new SteelColumnDrill(new SteelPoint(x, y, z), Up, diameter, diameter, depth);

        private static SteelPoint OutOf(SteelColumnRoom room) => SteelColumnRoom.OutOf(room.Face) is var out_ ? new SteelPoint(out_.X, 0, out_.Z) : default;

        private static SteelPoint RightOf(SteelColumnRoom room) => SteelColumnRoom.RightOf(SteelColumnRoom.OutOf(room.Face)) is var right ? new SteelPoint(right.X, 0, right.Z) : default;

        // Two holes of the flange of a beam, on what it rests on; or some rows of them.
        private static SteelColumnDrill[] Rests(SteelColumnRoom room, double out_, double gage, double y, double diameter, double depth, int rows = 1, double pitch = 0) => Enumerable.Range(0, Math.Max(0, rows))
            .SelectMany(row => new[] { -1, 1 }.Select(side => room.At(room.Offset + out_ + row * pitch, room.Middle + side * gage / 2))).Select(at => DownThrough(at.X, y, at.Z, diameter, depth)).ToArray();

        // The angle over a beam, which only keeps it from turning over: its two legs.
        private IEnumerable<SteelColumnPiece> TopAngleOf(SteelColumnPlacedArrival placed)
        {
            var (room, at, start, middle) = (placed.Room, placed.Index, placed.Room.Offset, placed.Room.Middle);
            var (top, wide) = (++_bodies, TopAngleLengthOf(placed) / 2);
            yield return OnSide(room, SteelColumnPieceKind.TopAngle, at, top, start, start + TopAngleThickness, middle - wide, middle + wide, placed.Top, placed.Top + TopAngleLeg);
            yield return OnSide(room, SteelColumnPieceKind.TopAngle, at, top, start + TopAngleThickness, start + TopAngleLeg, middle - wide, middle + wide, placed.Top, placed.Top + TopAngleThickness);
        }

        private IEnumerable<SteelColumnPiece> PiecesOf()
        {
            var content = Column.Content;
            var holes = GroupHoles.Select(hole => hole.Hole).Concat(Arrivals.SelectMany(arrival => arrival.Holes)).ToArray();
            var body = ++_bodies;
            foreach (var box in Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore))
                yield return Box(SteelColumnPieceKind.Profile, 0, body, box.MinX, box.MaxX, ProfileStart, ProfileEnd, box.MinZ, box.MaxZ,
                    holes.Where(hole => ReferenceEquals(hole.Room.Box, box)).Select(hole => new SteelColumnDrill(On(hole.Room, hole.Room.Offset, hole.Across, hole.Y), OutOf(hole.Room), hole.Width, hole.Height, hole.Room.Thickness)).ToArray());

            if (content.Base is { } plate)
            {
                var (x0, x1, z0, z1) = (plate.MoveX - plate.Width / 2, plate.MoveX + plate.Width / 2, plate.MoveZ - plate.Depth / 2, plate.MoveZ + plate.Depth / 2);
                const double Past = 0.75; // the grout goes a little past the plate
                if (plate.Grout > 0) yield return Box(SteelColumnPieceKind.Grout, 0, ++_bodies, x0 - Past, x1 + Past, -plate.Grout, 0, z0 - Past, z1 + Past);
                var drills = Anchors.Select(anchor => DownThrough(anchor.X, plate.Thickness, anchor.Z, AnchorHole, plate.Thickness)).ToList();
                if (plate.GroutHole is { } hole) drills.Add(DownThrough(hole.X, plate.Thickness, hole.Z, hole.Diameter, plate.Thickness));
                yield return Box(SteelColumnPieceKind.BasePlate, 0, ++_bodies, x0, x1, 0, plate.Thickness, z0, z1, drills.ToArray());
                if (plate.AnchorsDrawn && AnchorSize is { } size)
                    foreach (var anchor in Anchors)
                    {
                        var (half, over, across) = (size.Washer / 2, plate.Thickness + size.WasherThickness, size.Diameter * 0.75 + 0.0625); // a heavy nut is a half more than its bolt, and an eighth
                        yield return Box(SteelColumnPieceKind.Washer, anchor.Number, ++_bodies, anchor.X - half, anchor.X + half, plate.Thickness, over, anchor.Z - half, anchor.Z + half);
                        yield return Bar(SteelColumnPieceKind.Nut, anchor, across / Math.Cos(Math.PI / 6), 6, over, over + size.Diameter);
                        yield return Bar(SteelColumnPieceKind.Rod, anchor, size.Diameter / 2, 12, over + size.Diameter, over + 2 * size.Diameter) with { Radius = size.Diameter / 2 };
                    }
            }

            foreach (var placed in Gussets)
            {
                var gusset = content.Gussets[placed.Group];
                var (start, clip) = (placed.Room.Offset, Math.Max(0, Math.Min(gusset.Clip, MostClipOf(gusset))));
                var (foot, up) = gusset.IsAtTop ? (ProfileEnd, -1) : (ProfileStart, 1); // under the cap it hangs from it
                var outline = clip > 0
                    ? new[] { (start + clip, foot), (start + gusset.Along, foot), (start, foot + up * gusset.Tall), (start, foot + up * clip) }
                    : new[] { (start, foot), (start + gusset.Along, foot), (start, foot + up * gusset.Tall) };
                yield return Standing(placed.Room, gusset.IsAtTop ? SteelColumnPieceKind.CapGusset : SteelColumnPieceKind.Gusset, placed.Group, ++_bodies, outline, placed.Across - gusset.Thickness / 2,
                    placed.Across + gusset.Thickness / 2);
            }

            if (content.Cap is { } cap)
                yield return Box(SteelColumnPieceKind.Cap, 0, ++_bodies, cap.MoveX - cap.Width / 2, cap.MoveX + cap.Width / 2, ProfileEnd, Column.Height, cap.MoveZ - cap.Depth / 2, cap.MoveZ + cap.Depth / 2,
                    CapHoles.Select(hole => DownThrough(hole.X, Column.Height, hole.Z, cap.Holes.Diameter, cap.Thickness)).ToArray());

            foreach (var placed in Stiffeners)
            {
                var stiffener = content.Stiffeners[placed.Group];
                var (width, half, clip, room) = (StiffenerWidth, StiffenerLength / 2, Math.Max(0, Math.Min(stiffener.Clip, MostStiffenerClip)), placed.Room);
                var outline = clip > 0
                    ? new[] { (0.0, -half + clip), (0.0, half - clip), (clip, half), (width, half), (width, -half), (clip, -half) }
                    : new[] { (0.0, -half), (0.0, half), (width, half), (width, -half) };
                yield return new SteelColumnPiece(SteelColumnPieceKind.Stiffener, placed.Group, ++_bodies,
                    outline.Select(point => On(room, room.Offset + point.Item1, room.Middle + point.Item2, placed.Y - stiffener.Thickness / 2)).ToArray(), new SteelPoint(0, stiffener.Thickness, 0));
            }

            foreach (var placed in Arrivals)
                foreach (var piece in ReceiverOf(placed).Concat(BeamOf(placed))) yield return piece;
        }

        private static SteelPoint On(SteelColumnRoom room, double out_, double across, double y) => room.At(out_, across) is var at ? new SteelPoint(at.X, y, at.Z) : default;

        private SteelColumnPiece Bar(SteelColumnPieceKind kind, SteelColumnPlacedHole anchor, double radius, int sides, double y0, double y1) => new SteelColumnPiece(kind, anchor.Number, ++_bodies,
            Enumerable.Range(0, sides).Select(at => 2 * Math.PI * at / sides).Select(angle => new SteelPoint(anchor.X + radius * Math.Cos(angle), y0, anchor.Z + radius * Math.Sin(angle))).ToArray(), new SteelPoint(0, y1 - y0, 0));

        // What the column has for a beam: nothing for the ones that only ask for holes.
        private IEnumerable<SteelColumnPiece> ReceiverOf(SteelColumnPlacedArrival placed)
        {
            var (arrival, room, at, start, middle) = (placed.Arrival, placed.Room, placed.Index, placed.Room.Offset, placed.Room.Middle);
            if (arrival.Kind == SteelColumnArrivalKind.Seat && arrival.Seat is { } seat && placed.Legs is { } legs)
            {
                var (body, half) = (++_bodies, seat.Length / 2);
                yield return OnSide(room, SteelColumnPieceKind.Seat, at, body, start, start + legs.Thickness, middle - half, middle + half, placed.Bottom - legs.Up, placed.Bottom,
                    placed.Holes.Select(hole => new SteelColumnDrill(On(room, start + legs.Thickness, hole.Across, hole.Y), OutOf(room), hole.Width, hole.Height, legs.Thickness)).ToArray());
                yield return OnSide(room, SteelColumnPieceKind.Seat, at, body, start + legs.Thickness, start + legs.Out, middle - half, middle + half, placed.Bottom - legs.Thickness, placed.Bottom,
                    Rests(room, seat.FromColumn, seat.Gage, placed.Bottom, seat.HoleDiameter, legs.Thickness));
                if (seat.StiffenerThickness is double thickness)
                    yield return Standing(room, SteelColumnPieceKind.SeatStiffener, at, ++_bodies, StiffenerOf(legs).Select(point => (start + point.Out, placed.Bottom + point.Y)), middle - thickness / 2, middle + thickness / 2);
                if (seat.HasTopAngle)
                    foreach (var piece in TopAngleOf(placed)) yield return piece;
            }

            if (arrival.Kind == SteelColumnArrivalKind.FlangePlates && arrival.FlangePlates is { } plates)
            {
                var (half, end) = (plates.Width / 2, start + plates.Reach);
                foreach (var top in new[] { placed.Top + plates.Shim + plates.Thickness, placed.Bottom })
                    yield return OnSide(room, SteelColumnPieceKind.FlangePlate, at, ++_bodies, start, end, middle - half, middle + half, top - plates.Thickness, top,
                        Rests(room, plates.FromColumn, plates.Gage, top, plates.HoleDiameter, plates.Thickness, plates.Rows, plates.Pitch));
                // The filler goes with the beam, from where it starts to the tip of the plate, and as wide as the narrower of the two.
                if (plates.Shim > 0 && plates.Reach > ShortOf(arrival) && Math.Min(plates.Width, placed.Beam.Section.Width) / 2 is var wide)
                    yield return OnSide(room, SteelColumnPieceKind.Shim, at, ++_bodies, start + ShortOf(arrival), end, middle - wide, middle + wide, placed.Top, placed.Top + plates.Shim);
            }

            if (arrival.Kind is SteelColumnArrivalKind.ShearTab or SteelColumnArrivalKind.FlangePlates && arrival.Tab is { } tab)
            {
                var side = placed.WebSide;
                yield return OnSide(room, SteelColumnPieceKind.Tab, at, ++_bodies, start, start + tab.Width, side, side + tab.Thickness, placed.TabTop - tab.Height, placed.TabTop,
                    Enumerable.Range(0, Math.Max(0, tab.Rows)).Select(row => new SteelColumnDrill(On(room, start + tab.FromColumn, side + tab.Thickness, placed.TabTop - tab.FirstRow - row * tab.Pitch), RightOf(room), tab.HoleDiameter, tab.HoleDiameter, tab.Thickness)).ToArray());
            }

            if (arrival.Kind == SteelColumnArrivalKind.Bracket && arrival.Bracket is { } bracket)
            {
                yield return OnSide(room, SteelColumnPieceKind.Bracket, at, ++_bodies, start, start + bracket.Reach, middle - bracket.Width / 2, middle + bracket.Width / 2, placed.Bottom - bracket.Thickness, placed.Bottom,
                    Rests(room, bracket.FromColumn, bracket.Gage, placed.Bottom, bracket.HoleDiameter, bracket.Thickness));
                foreach (var across in RibsOf(bracket))
                    yield return Standing(room, SteelColumnPieceKind.Rib, at, ++_bodies,
                        new[] { (start, placed.Bottom - bracket.Thickness), (start + RibReachOf(bracket), placed.Bottom - bracket.Thickness), (start, placed.Bottom - bracket.Thickness - bracket.RibHeight) },
                        middle + across - bracket.RibThickness / 2, middle + across + bracket.RibThickness / 2);
                if (bracket.HasTopAngle)
                    foreach (var piece in TopAngleOf(placed)) yield return piece;
            }
        }

        /// <summary>The plate under a seat, inside of its corner, a quarter short of the tips of its legs: from the face of the column out, and down from its top.</summary>
        internal static IReadOnlyList<(double Out, double Y)> StiffenerOf((double Up, double Out, double Thickness) legs) =>
            new[] { (legs.Thickness, -legs.Thickness), (legs.Out - 0.25, -legs.Thickness), (legs.Thickness, -legs.Up + 0.25) };

        /// <summary>Where the ribs of a bracket are, from its middle.</summary>
        internal static IReadOnlyList<double> RibsOf(SteelColumnBracket bracket) => Enumerable.Range(0, Math.Max(0, bracket.Ribs)).Select(at => (at - (bracket.Ribs - 1) / 2.0) * bracket.RibSpacing).ToArray();

        /// <summary>A rib stays a half short of the edge of the shelf.</summary>
        internal static double RibReachOf(SteelColumnBracket bracket) => Math.Max(bracket.Reach / 2, bracket.Reach - 0.5);

        internal static double TopAngleLengthOf(SteelColumnPlacedArrival placed) => Math.Min(TopAngleLeg, placed.Beam.Section.FlangeWidth);

        /// <summary>How far from the column a beam starts: with its plate or its angles against it, half an inch short of it, or past its flanges with a long tab, two inches before its bolts.</summary>
        internal static double ShortOf(SteelColumnArrival arrival) =>
            arrival.Kind is SteelColumnArrivalKind.BeamPlate or SteelColumnArrivalKind.BeamAngles ? 0 : arrival.Tab is { } tab && tab.FromColumn > 3.5 ? tab.FromColumn - 2 : BeamRoom;

        // The first stretch of the beam, with what it has at that end, only to be seen.
        private IEnumerable<SteelColumnPiece> BeamOf(SteelColumnPlacedArrival placed)
        {
            var (beam, isRight, room, arrival) = (placed.Beam, placed.Arrival.AtRightEnd, placed.Room, placed.Arrival);
            var short_ = ShortOf(arrival);
            var start = room.Offset + short_;
            double Out(double x) => start + beam.FromFace(isRight, x);
            var body = ++_bodies;
            var from = Out(isRight ? beam.ProfileEnd : beam.ProfileStart);
            var reach = room.Offset + Math.Max(18, Math.Max(short_ + 12, Math.Max(arrival.Bracket?.Reach ?? 0, arrival.FlangePlates?.Reach ?? 0) + 6));
            foreach (var box in beam.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore))
                yield return OnSide(room, SteelColumnPieceKind.Beam, placed.Index, body, from, reach, placed.Across(box.MinZ), placed.Across(box.MaxZ), placed.Top + box.MinY, placed.Top + box.MaxY);
            if (beam.PlateAt(isRight) is { } plate)
                yield return OnSide(room, SteelColumnPieceKind.Beam, placed.Index, ++_bodies, Out(plate.Box.MinX), Out(plate.Box.MaxX), placed.Across(plate.Box.MinZ), placed.Across(plate.Box.MaxZ), placed.Top + plate.Box.MinY, placed.Top + plate.Box.MaxY);
            foreach (var angle in beam.AnglesAt(isRight))
            {
                var both = ++_bodies;
                var (heel, inner, toe, tip) = (angle.Outline[0], angle.Outline[3], angle.Outline[2], angle.Outline[5]);
                yield return OnSide(room, SteelColumnPieceKind.Beam, placed.Index, both, Out(heel.X), Out(inner.X), placed.Across(heel.Y), placed.Across(tip.Y), placed.Top + angle.MinY, placed.Top + angle.MaxY);
                yield return OnSide(room, SteelColumnPieceKind.Beam, placed.Index, both, Out(inner.X), Out(toe.X), placed.Across(heel.Y), placed.Across(toe.Y), placed.Top + angle.MinY, placed.Top + angle.MaxY);
            }

            foreach (var one in beam.Gussets.Where(one => one.IsRight == isRight))
                yield return Standing(room, SteelColumnPieceKind.Beam, placed.Index, ++_bodies, one.Triangle.Select(point => (Out(point.X), placed.Top + point.Y)), placed.Across(one.MinZ), placed.Across(one.MaxZ));
            foreach (var one in beam.GussetPlates.Where(one => one.IsRight == isRight))
                yield return Standing(room, SteelColumnPieceKind.Beam, placed.Index, ++_bodies, one.Outline.Select(point => (Out(point.X), placed.Top + point.Y)), placed.Across(-one.Width / 2), placed.Across(one.Width / 2));
        }
    }
}
