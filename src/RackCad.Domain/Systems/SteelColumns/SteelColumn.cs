using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Domain.Systems.SteelColumns
{
    // I-88 (ADR-0086): a loose steel column. All of it is immutable and in inches. It keeps what the user decides; the cut length, the heights that come from a beam, the holes of
    // that beam, the views and the BOM are computed from it (SteelColumnParts in Application). Heights go up from the underside of the base plate; seen from the front of the
    // column, X goes to the right and Z to the front.

    /// <summary>A side of the column, as it stands: where a beam comes from.</summary>
    public enum SteelColumnFace
    {
        Right = 0,
        Left,
        Front,
        Back,
    }

    /// <summary>What a height is measured from.</summary>
    public enum SteelColumnFrom
    {
        /// <summary>Up from the underside of the base plate.</summary>
        Bottom = 0,

        /// <summary>Down from the top of the column.</summary>
        Top,
    }

    /// <summary>
    /// A part of the section, whichever way the column stands: what is welded to it or goes through it turns with it. The first and the second are the two flanges, the two walls
    /// across the depth of a tube, or the two faces of the short leg of an angle; the open side is the one a channel opens to, and the one behind, its back. In a W, those two are
    /// the faces of its web.
    /// </summary>
    public enum SteelColumnPlace
    {
        First = 0,
        Second,
        FirstAndSecond,
        Open,
        Behind,
        OpenAndBehind,

        /// <summary>Only of gussets: in line with each flange, from its two tips.</summary>
        FlangeTips,
    }

    /// <summary>What the column has to receive a beam.</summary>
    public enum SteelColumnArrivalKind
    {
        /// <summary>An angle the beam rests on.</summary>
        Seat = 0,

        /// <summary>A plate welded to the column and bolted to the web of the beam.</summary>
        ShearTab,

        /// <summary>A shelf of plate with gussets under it.</summary>
        Bracket,

        /// <summary>Only the holes of the end plate of the beam.</summary>
        BeamPlate,

        /// <summary>Only the holes of the connection angles of the beam, which are pieces of the beam (D-25).</summary>
        BeamAngles,

        /// <summary>A plate on each flange of the beam, bolted to it, and the one of its web: the three welded to the column (D-85).</summary>
        FlangePlates,
    }

    /// <summary>On which faces of the web a stiffener goes. A channel only has one, whatever this says.</summary>
    public enum SteelColumnStiffenerSides
    {
        Both = 0,
        Open,
        Behind,
    }

    /// <summary>The hole of the base plate the grout goes through, from the middle of the column.</summary>
    public sealed record SteelColumnGroutHole(double Diameter, double X, double Z);

    /// <summary>
    /// The base plate and its anchors. <see cref="Width"/> goes from side to side and <see cref="Depth"/> from back to front; <see cref="MoveX"/> and <see cref="MoveZ"/> move its
    /// middle to the right and to the front of the column. The anchors are in rows, spread between the ones at <see cref="EdgeX"/> and <see cref="EdgeZ"/> of the edges.
    /// </summary>
    public sealed record SteelColumnBasePlate
    {
        public double Width { get; init; }

        public double Depth { get; init; }

        public double Thickness { get; init; }

        public double MoveX { get; init; }

        public double MoveZ { get; init; }

        public double AnchorDiameter { get; init; }

        /// <summary>The hole of an anchor; null for the one the table of AISC gives its diameter.</summary>
        public double? HoleDiameter { get; init; }

        public int AnchorsAcross { get; init; } = 2;

        public int AnchorsDeep { get; init; } = 2;

        /// <summary>With three rows or more both ways, only the ones around: none inside.</summary>
        public bool OnlyAround { get; init; } = true;

        public double EdgeX { get; init; }

        public double EdgeZ { get; init; }

        /// <summary>The washers, the nuts and the rods are in the views; without them, its holes are what is seen.</summary>
        public bool AnchorsDrawn { get; init; } = true;

        /// <summary>The grout under the plate; it is drawn and never counted. Zero for none.</summary>
        public double Grout { get; init; }

        public SteelColumnGroutHole GroutHole { get; init; }
    }

    /// <summary>
    /// A group of equal gussets on the base plate, or under the cap: triangles between it and the column, <see cref="Along"/> on the plate and <see cref="Tall"/> on the column, without
    /// the corner of <see cref="Clip"/>. <see cref="Count"/> of them on each face, <see cref="Spacing"/> apart; at the tips of the flanges there is always one at each.
    /// </summary>
    public sealed record SteelColumnGusset
    {
        /// <summary>Under the cap, and not on the base plate (D-85).</summary>
        public bool IsAtTop { get; init; }

        public SteelColumnPlace Place { get; init; }

        public int Count { get; init; } = 1;

        public double Spacing { get; init; }

        public double Thickness { get; init; }

        public double Along { get; init; }

        public double Tall { get; init; }

        public double Clip { get; init; }
    }

    /// <summary>The holes of the cap, centred in it: <see cref="Across"/> from side to side and <see cref="Deep"/> from back to front.</summary>
    public sealed record SteelColumnCapHoles(double Diameter, int Across, int Deep, double SpacingX, double SpacingZ);

    /// <summary>The plate at the top of the column. The beam over it is only to look at its holes: it is neither drawn nor counted.</summary>
    public sealed record SteelColumnCap
    {
        public double Width { get; init; }

        public double Depth { get; init; }

        public double Thickness { get; init; }

        public double MoveX { get; init; }

        public double MoveZ { get; init; }

        /// <summary>Its holes; null for none.</summary>
        public SteelColumnCapHoles Holes { get; init; }

        public string BeamSectionId { get; init; }

        /// <summary>That beam goes from the front to the back, not from side to side.</summary>
        public bool BeamRunsDeep { get; init; }
    }

    /// <summary>
    /// The angle a beam rests on, with its top at the bottom of the beam. <see cref="FromColumn"/> is from the face of the column to the two holes of the beam, <see cref="Gage"/>
    /// apart.
    /// </summary>
    public sealed record SteelColumnSeat
    {
        /// <summary>The id of the angle in the AISC catalog.</summary>
        public string SectionId { get; init; }

        /// <summary>The long leg goes against the column; in an angle of equal legs it says nothing.</summary>
        public bool LongLegUp { get; init; }

        public double Length { get; init; }

        /// <summary>Bolted to the column; else, welded in the shop.</summary>
        public bool IsBolted { get; init; }

        /// <summary>The thickness of the plate under it; null for none.</summary>
        public double? StiffenerThickness { get; init; }

        /// <summary>The small angle over the beam, which only keeps it from turning over.</summary>
        public bool HasTopAngle { get; init; }

        public double HoleDiameter { get; init; }

        public double Gage { get; init; }

        public double FromColumn { get; init; }
    }

    /// <summary>The plate bolted to the web of a beam. <see cref="Top"/> is from the top of the beam to the top of the plate; null for centred in its depth.</summary>
    public sealed record SteelColumnTab
    {
        public double Width { get; init; }

        public double Height { get; init; }

        public double Thickness { get; init; }

        public double? Top { get; init; }

        public double HoleDiameter { get; init; }

        public int Rows { get; init; }

        public double Pitch { get; init; }

        /// <summary>From the top of the plate to its first hole.</summary>
        public double FirstRow { get; init; }

        /// <summary>From the face of the column to the holes.</summary>
        public double FromColumn { get; init; }
    }

    /// <summary>A shelf of plate <see cref="Reach"/> out of the column, on <see cref="Ribs"/> triangles of plate, with the two holes of the beam that rests on it.</summary>
    public sealed record SteelColumnBracket
    {
        public double Width { get; init; }

        public double Reach { get; init; }

        public double Thickness { get; init; }

        public int Ribs { get; init; } = 2;

        public double RibSpacing { get; init; }

        public double RibHeight { get; init; }

        public double RibThickness { get; init; }

        /// <summary>The small angle over the beam, the same one of a seat (D-85).</summary>
        public bool HasTopAngle { get; init; }

        public double HoleDiameter { get; init; }

        public double Gage { get; init; }

        public double FromColumn { get; init; }
    }

    /// <summary>
    /// The two equal plates over and under a beam, welded to the column and bolted to its flanges. The lower one is against the beam; the upper one leaves <see cref="Shim"/> over it,
    /// so the beam goes in between them, and a filler takes that room. Their holes are <see cref="Rows"/> rows of two, <see cref="Gage"/> apart, the first one at
    /// <see cref="FromColumn"/> of the face of the column.
    /// </summary>
    public sealed record SteelColumnFlangePlates
    {
        public double Width { get; init; }

        /// <summary>How far out of the column they go.</summary>
        public double Reach { get; init; }

        public double Thickness { get; init; }

        public double Shim { get; init; }

        public double HoleDiameter { get; init; }

        public int Rows { get; init; }

        public double Pitch { get; init; }

        public double Gage { get; init; }

        public double FromColumn { get; init; }
    }

    /// <summary>
    /// A beam that arrives at the column and what the column has for it. <see cref="At"/> is to the top of the beam. The column keeps its own copy of the beam, so it is drawn and
    /// counted alone: when it comes from a template of the drawing, that copy is of when it was chosen. Only the parts of <see cref="Kind"/> are there; the others are null.
    /// </summary>
    public sealed record SteelColumnArrival
    {
        public SteelColumnFace Face { get; init; }

        public SteelColumnFrom From { get; init; }

        public double At { get; init; }

        /// <summary>What the beam is: a template of the drawing, or only a section of the catalog.</summary>
        public SteelBeamContent Beam { get; init; }

        public string BeamTemplateId { get; init; }

        public string BeamTemplateName { get; init; }

        /// <summary>The beam arrives with its right end, not with its left one.</summary>
        public bool AtRightEnd { get; init; }

        public SteelColumnArrivalKind Kind { get; init; }

        public SteelColumnSeat Seat { get; init; }

        public SteelColumnTab Tab { get; init; }

        public SteelColumnBracket Bracket { get; init; }

        /// <summary>The plates of its flanges; with them the one of its web is <see cref="Tab"/>.</summary>
        public SteelColumnFlangePlates FlangePlates { get; init; }
    }

    /// <summary>
    /// Stiffeners between the flanges of the column, against its web: at one height, or at two, in front of the flanges of the beam of <see cref="Arrival"/> (its place in the list
    /// of the column, from zero), which they follow.
    /// </summary>
    public sealed record SteelColumnStiffener
    {
        public int? Arrival { get; init; }

        public SteelColumnFrom From { get; init; }

        /// <summary>To the middle of the plate; it says nothing in front of a beam.</summary>
        public double At { get; init; }

        public SteelColumnStiffenerSides Sides { get; init; }

        public double Thickness { get; init; }

        /// <summary>The cut of its corners at the web, for the curve of the section; zero for none.</summary>
        public double Clip { get; init; }
    }

    /// <summary>
    /// A group of holes through a part of the section, <see cref="Count"/> times, <see cref="Every"/> apart: <see cref="Across"/> of them side by side, centred there, in
    /// <see cref="Rows"/>. <see cref="At"/> is to its first row, and the others go on away from there.
    /// </summary>
    public sealed record SteelColumnHoleGroup
    {
        public SteelColumnPlace Place { get; init; }

        public double Diameter { get; init; }

        /// <summary>The height of a slotted hole, whose width is <see cref="Diameter"/>; null for a round one.</summary>
        public double? SlotLength { get; init; }

        public int Across { get; init; } = 1;

        public int Rows { get; init; } = 1;

        public double Gage { get; init; }

        public double Pitch { get; init; }

        public SteelColumnFrom From { get; init; }

        public double At { get; init; }

        public int Count { get; init; } = 1;

        public double Every { get; init; }
    }

    /// <summary>What makes two columns the same piece but for their height: what a template of the drawing gives. Two are equal when every value of them is.</summary>
    public sealed record SteelColumnContent
    {
        /// <summary>The id of the section in the AISC catalog.</summary>
        public string SectionId { get; init; }

        /// <summary>How the section is turned, seen from the top: 0, 90, 180 or 270 degrees. At zero its first flange is at the right and it opens to the front.</summary>
        public int Rotation { get; init; }

        /// <summary>The section is mirrored before it is turned; only an angle needs it.</summary>
        public bool Mirrored { get; init; }

        /// <summary>The base plate; null for none: the column is welded to another piece.</summary>
        public SteelColumnBasePlate Base { get; init; }

        public IReadOnlyList<SteelColumnGusset> Gussets { get; init; } = Array.Empty<SteelColumnGusset>();

        /// <summary>The plate at the top; null for none.</summary>
        public SteelColumnCap Cap { get; init; }

        public IReadOnlyList<SteelColumnArrival> Arrivals { get; init; } = Array.Empty<SteelColumnArrival>();

        public IReadOnlyList<SteelColumnStiffener> Stiffeners { get; init; } = Array.Empty<SteelColumnStiffener>();

        public IReadOnlyList<SteelColumnHoleGroup> HoleGroups { get; init; } = Array.Empty<SteelColumnHoleGroup>();

        public bool Equals(SteelColumnContent other) =>
            other != null && SectionId == other.SectionId && Rotation == other.Rotation && Mirrored == other.Mirrored && Equals(Base, other.Base) && Equals(Cap, other.Cap)
            && Same(Gussets, other.Gussets) && Same(Arrivals, other.Arrivals) && Same(Stiffeners, other.Stiffeners) && Same(HoleGroups, other.HoleGroups);

        public override int GetHashCode() => HashCode.Combine(SectionId, Rotation, Mirrored, Base, Cap, Arrivals?.Count, Stiffeners?.Count, HoleGroups?.Count);

        // A record compares its lists by reference: two columns read from the drawing would never be the same.
        private static bool Same<T>(IReadOnlyList<T> one, IReadOnlyList<T> other)
        {
            if (ReferenceEquals(one, other)) return true;
            if (one == null || other == null || one.Count != other.Count) return false;
            for (var at = 0; at < one.Count; at++)
                if (!Equals(one[at], other[at])) return false;
            return true;
        }
    }

    /// <summary>
    /// A loose steel column. <see cref="Height"/> is from the underside of its base plate to its top, with both plates. With <see cref="TemplateId"/> its content is the one of that
    /// template of the drawing: a column written with another one does not keep it.
    /// </summary>
    public sealed record SteelColumn
    {
        public string Name { get; init; } = string.Empty;

        public double Height { get; init; }

        public SteelColumnContent Content { get; init; } = new SteelColumnContent();

        public string TemplateId { get; init; }

        public string TemplateName { get; init; }
    }

    /// <summary>A template of the drawing for columns: a name for a content.</summary>
    public sealed record SteelColumnTemplate(string Id, string Name, SteelColumnContent Content);
}
