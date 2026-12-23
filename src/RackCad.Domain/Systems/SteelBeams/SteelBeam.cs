using System;
using System.Collections.Generic;

namespace RackCad.Domain.Systems.SteelBeams
{
    // I-88 (ADR-0085): a loose steel beam. All of it is immutable and in inches. It keeps what the user decides; the cut length, the automatic
    // measures, the views and the BOM are computed from it (SteelBeamParts in Application).

    /// <summary>What a beam has at one end.</summary>
    public enum SteelBeamEndKind
    {
        /// <summary>Nothing: it goes on a seat angle, which belongs to the piece that holds the beam.</summary>
        None = 0,

        /// <summary>A plate welded to the tip, for the web of another beam or the side of a column.</summary>
        EndPlate,

        /// <summary>A plate under the tip, to rest the beam on a column.</summary>
        BearingPlate,

        /// <summary>One or two angles on the web, which leave the shop with the beam (D-25).</summary>
        WebAngles,
    }

    /// <summary>Where the top of an end plate is.</summary>
    public enum SteelBeamPlateHeight
    {
        /// <summary>The plate is centred in the depth of the beam.</summary>
        Centered = 0,

        /// <summary>Its top is <see cref="SteelBeamPlate.HeightOffset"/> under the top of the beam.</summary>
        BelowTop,

        /// <summary>Its top is <see cref="SteelBeamPlate.HeightOffset"/> over the top of the beam.</summary>
        AboveTop,
    }

    /// <summary>To which side of the beam a plate is moved. The front is the side the frontal view shows, at both ends.</summary>
    public enum SteelBeamShift
    {
        Centered = 0,
        Front,
        Back,
    }

    /// <summary>What a position along the beam is measured from.</summary>
    public enum SteelBeamFrom
    {
        LeftEnd = 0,
        RightEnd,
        Center,
    }

    /// <summary>On which sides of the web a stiffener goes. A channel only has one, whatever this says.</summary>
    public enum SteelBeamStiffenerSides
    {
        Both = 0,
        Front,
        Back,
    }

    /// <summary>Which flange a stiffener that does not reach both is against, as the section is placed; in one that lies down, the top one is the front one.</summary>
    public enum SteelBeamFlange
    {
        Top = 0,
        Bottom,
    }

    /// <summary>
    /// Which part of the section a group of holes goes through, as it is placed: in a tube, the web is its two sides and a flange, its top or its bottom. In a section that lies
    /// down, the top flange is the front one.
    /// </summary>
    public enum SteelBeamHolePlace
    {
        Web = 0,
        TopFlange,
        BottomFlange,
        BothFlanges,
    }

    /// <summary>At which ends a group of gussets goes.</summary>
    public enum SteelBeamGussetEnds
    {
        Left = 0,
        Right,
        Both,
    }

    /// <summary>On which side of the depth a group of gussets goes.</summary>
    public enum SteelBeamGussetPlace
    {
        Below = 0,
        Above,
        Both,
    }

    /// <summary>
    /// The holes of a plate, in rows and columns. In an end plate a row is horizontal; in a bearing plate the rows follow one another along the beam. Without
    /// <see cref="FirstRow"/> they are centred in the plate; with it, that is the distance from the edge (the top one of an end plate, the one at the tip of a bearing plate).
    /// An end plate may have one row more, <see cref="LowerRow"/> from its bottom edge: the bolts under a gusset.
    /// </summary>
    public sealed record SteelBeamHoles(double Diameter, int Rows, int Columns, double Pitch, double Gage, double? FirstRow = null, double? LowerRow = null)
    {
        public int Count => (Rows + (LowerRow.HasValue ? 1 : 0)) * Columns;
    }

    /// <summary>The plate of an end. <see cref="Height"/> is vertical in an end plate and along the beam in a bearing plate.</summary>
    public sealed record SteelBeamPlate
    {
        public double Width { get; init; }

        public double Height { get; init; }

        public double Thickness { get; init; }

        /// <summary>Only of an end plate.</summary>
        public SteelBeamPlateHeight HeightMode { get; init; }

        public double HeightOffset { get; init; }

        public SteelBeamShift Shift { get; init; }

        public double ShiftOffset { get; init; }

        /// <summary>Only of a bearing plate: how far from the tip of the beam it starts.</summary>
        public double FromEnd { get; init; }

        /// <summary>Its holes; null for none.</summary>
        public SteelBeamHoles Holes { get; init; }
    }

    /// <summary>
    /// The connection angles of an end: one at the front of the web or one at each side of it. Their outer face is the end of the beam, and the section stays
    /// <see cref="Setback"/> short of it. The gages are measured from the heel of the angle: <see cref="WebGage"/> on the leg of the web, which only has holes when it is
    /// <see cref="IsBolted"/>, and <see cref="OtherGage"/> on the one that goes to the other piece.
    /// </summary>
    public sealed record SteelBeamWebAngles
    {
        /// <summary>The id of the angle in the AISC catalog.</summary>
        public string SectionId { get; init; }

        /// <summary>The long leg goes on the web; in an angle of equal legs it says nothing.</summary>
        public bool LongLegOnWeb { get; init; }

        public bool AtBothSides { get; init; }

        /// <summary>What the angle is cut to, along the depth of the beam.</summary>
        public double Height { get; init; }

        /// <summary>From the top of the beam to the top of the angle; null for centred in the depth.</summary>
        public double? Top { get; init; }

        public double Setback { get; init; }

        /// <summary>Bolted to the web; else, welded in the shop.</summary>
        public bool IsBolted { get; init; }

        public double HoleDiameter { get; init; }

        public int Rows { get; init; }

        public double Pitch { get; init; }

        /// <summary>From the top of the angle to its first row of holes.</summary>
        public double FirstRow { get; init; }

        public double WebGage { get; init; }

        public double OtherGage { get; init; }
    }

    /// <summary>What is cut of a corner of the beam, with its flange: along the beam from its outer face, and down from its edge.</summary>
    public sealed record SteelBeamCope(double Length, double Depth);

    /// <summary>
    /// One end of the beam. <see cref="Plate"/> is of an end plate or a bearing plate, and <see cref="Angles"/> of the web angles; each is null in the other kinds.
    /// </summary>
    public sealed record SteelBeamEnd(SteelBeamEndKind Kind, SteelBeamPlate Plate = null, SteelBeamWebAngles Angles = null)
    {
        public static SteelBeamEnd Nothing { get; } = new SteelBeamEnd(SteelBeamEndKind.None);

        public SteelBeamCope TopCope { get; init; }

        public SteelBeamCope BottomCope { get; init; }

        /// <summary>The section of the beam that receives this end in its web, both with their tops level; null when it is not said. It only says whether they clash.</summary>
        public string ReceivingSectionId { get; init; }
    }

    /// <summary>
    /// A group of equal stiffeners: plates between the flanges, against the web. <see cref="Count"/> places from <see cref="At"/>, <see cref="Spacing"/> apart, towards the
    /// other end; from the centre, <see cref="At"/> moves the group to the right. No <see cref="Width"/> is up to the edge of the flange, and no <see cref="Height"/> is from
    /// flange to flange: they follow the section when it changes.
    /// </summary>
    public sealed record SteelBeamStiffener
    {
        public SteelBeamFrom From { get; init; }

        public double At { get; init; }

        public int Count { get; init; } = 1;

        public double Spacing { get; init; }

        public SteelBeamStiffenerSides Sides { get; init; }

        public double Thickness { get; init; }

        public double? Width { get; init; }

        public double? Height { get; init; }

        /// <summary>Which flange it is against when it does not reach both.</summary>
        public SteelBeamFlange Against { get; init; }

        /// <summary>The cut of its corners at the web, for the fillet of the section; zero for none.</summary>
        public double Clip { get; init; }
    }

    /// <summary>The plate that closes a gusset along its sloped side. Without <see cref="Width"/> it is as wide as the beam; its length comes from the gusset.</summary>
    public sealed record SteelBeamGussetPlate(double Thickness, double? Width = null);

    /// <summary>
    /// A group of equal gussets: triangles between the end plate and the flange, over or under the beam. <see cref="Along"/> is the side on the flange and
    /// <see cref="Tall"/> the one on the plate; <see cref="Count"/> of them across the beam, <see cref="Spacing"/> apart.
    /// </summary>
    public sealed record SteelBeamGusset
    {
        public SteelBeamGussetEnds Ends { get; init; }

        public SteelBeamGussetPlace Place { get; init; }

        public int Count { get; init; } = 1;

        public double Spacing { get; init; }

        public double Thickness { get; init; }

        public double Along { get; init; }

        public double Tall { get; init; }

        /// <summary>The plate that closes them, one for all the ones across; null for none.</summary>
        public SteelBeamGussetPlate Plate { get; init; }
    }

    /// <summary>
    /// A group of holes through the web or a flange, <see cref="Count"/> times, <see cref="Every"/> apart. Its <see cref="Columns"/> follow the beam and its <see cref="Rows"/> go
    /// across: down the web, or from side to side of a flange, always centred there. <see cref="At"/> is to its first column, from an end, or to its middle, from the centre.
    /// </summary>
    public sealed record SteelBeamHoleGroup
    {
        public SteelBeamHolePlace Place { get; init; }

        public double Diameter { get; init; }

        /// <summary>The length along the beam of a slotted hole, whose height is <see cref="Diameter"/>; null for a round one.</summary>
        public double? SlotLength { get; init; }

        public int Rows { get; init; } = 1;

        public int Columns { get; init; } = 1;

        public double RowSpacing { get; init; }

        public double ColumnSpacing { get; init; }

        public SteelBeamFrom From { get; init; }

        public double At { get; init; }

        /// <summary>Of a group in the web: from the top of the section (its front edge, lying down) to its first row; null for centred.</summary>
        public double? Top { get; init; }

        public int Count { get; init; } = 1;

        public double Every { get; init; }
    }

    /// <summary>
    /// What makes two beams the same piece but for their length: what a template of the drawing gives (ADR-0085 §6). Two are equal when every value of them is.
    /// </summary>
    public sealed record SteelBeamContent
    {
        /// <summary>The id of the section in the AISC catalog.</summary>
        public string SectionId { get; init; }

        /// <summary>How the section is turned, seen from the left end: 0, 90, 180 or 270 degrees.</summary>
        public int Rotation { get; init; }

        /// <summary>The section is mirrored before it is turned; only an angle needs it.</summary>
        public bool Mirrored { get; init; }

        public SteelBeamEnd Left { get; init; } = SteelBeamEnd.Nothing;

        public SteelBeamEnd Right { get; init; } = SteelBeamEnd.Nothing;

        public IReadOnlyList<SteelBeamStiffener> Stiffeners { get; init; } = Array.Empty<SteelBeamStiffener>();

        public IReadOnlyList<SteelBeamGusset> Gussets { get; init; } = Array.Empty<SteelBeamGusset>();

        public IReadOnlyList<SteelBeamHoleGroup> HoleGroups { get; init; } = Array.Empty<SteelBeamHoleGroup>();

        /// <summary>The radius of the inner corner of every cope.</summary>
        public double CopeRadius { get; init; }

        public bool Equals(SteelBeamContent other) =>
            other != null && SectionId == other.SectionId && Rotation == other.Rotation && Mirrored == other.Mirrored && Equals(Left, other.Left) && Equals(Right, other.Right)
            && CopeRadius == other.CopeRadius && Same(HoleGroups, other.HoleGroups) && Same(Stiffeners, other.Stiffeners) && Same(Gussets, other.Gussets);

        public override int GetHashCode() => HashCode.Combine(SectionId, Rotation, Mirrored, Left, Right, Stiffeners?.Count, Gussets?.Count, HoleGroups?.Count);

        // A record compares its lists by reference: two beams read from the drawing would never be the same.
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
    /// A loose steel beam. <see cref="Length"/> is from outer face to outer face, with its end plates. With <see cref="TemplateId"/> its content is the one of that template of
    /// the drawing: a beam written with another one does not keep it.
    /// </summary>
    public sealed record SteelBeam
    {
        public string Name { get; init; } = string.Empty;

        public double Length { get; init; }

        public SteelBeamContent Content { get; init; } = new SteelBeamContent();

        public string TemplateId { get; init; }

        public string TemplateName { get; init; }
    }

    /// <summary>A template of the drawing for beams: a name for a content.</summary>
    public sealed record SteelBeamTemplate(string Id, string Name, SteelBeamContent Content);
}
