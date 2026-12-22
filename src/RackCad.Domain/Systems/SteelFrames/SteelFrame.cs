using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Domain.Systems.SteelFrames
{
    // I-88 (ADR-0087): a rigid frame: two columns and a beam. All of it is immutable and in inches. It keeps what the user decides; the length of the beam, the height of each column,
    // the holes that both pieces share, the views and the BOM are computed from it (SteelFrameParts in Application). Heights go up from the underside of the base plates; seen from the
    // front of the frame, X goes to the right, from the axis of column A, and Z to the front.

    /// <summary>What the span of the frame is measured between: the one that was given stays when a section changes.</summary>
    public enum SteelFrameSpanMode
    {
        /// <summary>From the middle of one column to the middle of the other.</summary>
        Axes = 0,

        /// <summary>Between the inner faces of the two columns.</summary>
        Faces,
    }

    /// <summary>What the height of the frame is measured to.</summary>
    public enum SteelFrameHeightMode
    {
        /// <summary>To the top of the beam.</summary>
        TopOfBeam = 0,

        /// <summary>To what is lowest under the beam, its joints among it: what is left to go through.</summary>
        Clear,
    }

    /// <summary>How the beam is joined to a column.</summary>
    public enum SteelFrameJointKind
    {
        /// <summary>A plate at the end of the beam, with a gusset under it closed by another plate.</summary>
        HaunchPlate = 0,

        /// <summary>A plate at the end of the beam, level with it or past it.</summary>
        EndPlate,

        /// <summary>A plate over the beam and another under it, welded to the column, and one for its web.</summary>
        FlangePlates,

        /// <summary>The beam rests on an angle.</summary>
        Seat,

        /// <summary>The beam rests on a shelf of plate with gussets.</summary>
        Bracket,

        /// <summary>A plate welded to the column and bolted to the web of the beam.</summary>
        ShearTab,

        /// <summary>Angles on the web of the beam, which are pieces of it (D-25), bolted to the column.</summary>
        WebAngles,

        /// <summary>The beam goes over the column: a plate under the beam on the cap of the column.</summary>
        OverPlates,

        /// <summary>The beam goes over the column, bolted to its cap through its lower flange.</summary>
        OverFlange,
    }

    /// <summary>Where the bolts of a beam that goes over the column are.</summary>
    public enum SteelFrameBolts
    {
        /// <summary>Between the flanges of the column, or at the sides of a tube.</summary>
        Inside = 0,

        /// <summary>Out of the flanges, or before and after a tube.</summary>
        Outside,

        Both,
    }

    // In a joint, a measure without a value is the one RackCad proposes for its beam and its column, and it follows them when they change (SteelFrameJoints.Resolve).

    /// <summary>The gusset under the beam and the plate that closes it: <see cref="Along"/> on the beam and <see cref="Tall"/> on the end plate.</summary>
    public sealed record SteelFrameHaunch(double Along, double Tall, double Thickness, double PlateThickness);

    /// <summary>
    /// The plate at the end of the beam: how much it goes over the beam and under it. With a <see cref="Haunch"/>, how much it goes down comes from it. Its height and its rows of holes
    /// come from the beam; the holes are the ones of the flange of the column too.
    /// </summary>
    public sealed record SteelFrameEndPlate
    {
        public double Above { get; init; }

        public double Below { get; init; }

        public double Thickness { get; init; }

        public double HoleDiameter { get; init; }

        public double Gage { get; init; }

        public double Pitch { get; init; }

        /// <summary>Only of <see cref="SteelFrameJointKind.HaunchPlate"/>.</summary>
        public SteelFrameHaunch Haunch { get; init; }
    }

    /// <summary>The plate on the web of the beam. <see cref="Top"/> is from the top of the beam to the top of the plate; null for centred in its depth.</summary>
    public sealed record SteelFrameTab
    {
        public double Width { get; init; }

        public double? Height { get; init; }

        public double Thickness { get; init; }

        public double? Top { get; init; }

        public double HoleDiameter { get; init; }

        public int? Rows { get; init; }

        public double Pitch { get; init; }

        /// <summary>From the top of the plate to its first hole.</summary>
        public double FirstRow { get; init; }

        /// <summary>From the face of the column to the holes.</summary>
        public double FromColumn { get; init; }
    }

    /// <summary>
    /// The two equal plates of the flanges of the beam, welded to the column: <see cref="Rows"/> of two holes from <see cref="FromColumn"/> on, which say how long they are. The one over
    /// the beam stays <see cref="Shim"/> away from it, so that it goes in.
    /// </summary>
    public sealed record SteelFrameFlangePlates
    {
        public double? Width { get; init; }

        public double Thickness { get; init; }

        public double Shim { get; init; }

        public double HoleDiameter { get; init; }

        public int Rows { get; init; }

        public double Pitch { get; init; }

        public double FromColumn { get; init; }

        public double? Gage { get; init; }
    }

    /// <summary>The angle the beam rests on; its two holes are the ones of the flange of the beam too.</summary>
    public sealed record SteelFrameSeat
    {
        /// <summary>The id of the angle in the AISC catalog.</summary>
        public string SectionId { get; init; }

        public bool LongLegUp { get; init; }

        public double? Length { get; init; }

        /// <summary>Bolted to the column; else, welded in the shop.</summary>
        public bool IsBolted { get; init; }

        /// <summary>The thickness of the plate under it; null for none.</summary>
        public double? StiffenerThickness { get; init; }

        /// <summary>The small angle over the beam, which only keeps it from turning over.</summary>
        public bool HasTopAngle { get; init; }

        public double HoleDiameter { get; init; }

        public double? Gage { get; init; }

        public double FromColumn { get; init; }
    }

    /// <summary>The shelf of plate the beam rests on, <see cref="Reach"/> out of the column, on <see cref="Ribs"/> triangles of plate.</summary>
    public sealed record SteelFrameBracket
    {
        public double? Width { get; init; }

        public double Reach { get; init; }

        public double Thickness { get; init; }

        public int Ribs { get; init; }

        public double? RibSpacing { get; init; }

        public double RibHeight { get; init; }

        public double RibThickness { get; init; }

        public bool HasTopAngle { get; init; }

        public double HoleDiameter { get; init; }

        public double? Gage { get; init; }

        public double FromColumn { get; init; }
    }

    /// <summary>The angles on the web of the beam, against the column. The gages are measured from the heel of the angle.</summary>
    public sealed record SteelFrameWebAngles
    {
        /// <summary>The id of the angle in the AISC catalog.</summary>
        public string SectionId { get; init; }

        public bool LongLegOnWeb { get; init; }

        public bool AtBothSides { get; init; }

        /// <summary>What they are cut to; they are centred in the depth of the beam.</summary>
        public double? Height { get; init; }

        /// <summary>Bolted to the web; else, welded in the shop.</summary>
        public bool IsBolted { get; init; }

        public double HoleDiameter { get; init; }

        public int? Rows { get; init; }

        public double Pitch { get; init; }

        /// <summary>From the top of the angle to its first row of holes.</summary>
        public double FirstRow { get; init; }

        public double WebGage { get; init; }

        public double OtherGage { get; init; }
    }

    /// <summary>The plate welded under a beam that goes over the column, on its cap; without its measures it is as large as the cap.</summary>
    public sealed record SteelFrameBearingPlate(double Thickness, double? Along = null, double? Across = null);

    /// <summary>The two gussets under a cap that goes past the column.</summary>
    public sealed record SteelFrameCapGusset(double Tall, double Thickness);

    /// <summary>
    /// A beam that goes over the column and <see cref="Overhang"/> past it. The cap of the column is the one of the joint: <see cref="CapAlong"/> goes with the beam and
    /// <see cref="CapAcross"/> across it. The bolts are pairs, <see cref="Gage"/> across the beam: the inner ones <see cref="InnerSpacing"/> apart along it and the outer ones
    /// <see cref="OuterSpacing"/>.
    /// </summary>
    public sealed record SteelFrameOver
    {
        public double Overhang { get; init; }

        public double? CapAlong { get; init; }

        public double? CapAcross { get; init; }

        public double CapThickness { get; init; }

        public SteelFrameBolts? Bolts { get; init; }

        public double? InnerSpacing { get; init; }

        public double? OuterSpacing { get; init; }

        public double? Gage { get; init; }

        public double HoleDiameter { get; init; }

        /// <summary>Only of <see cref="SteelFrameJointKind.OverPlates"/>.</summary>
        public SteelFrameBearingPlate Bearing { get; init; }

        /// <summary>The gussets under the cap; null for none.</summary>
        public SteelFrameCapGusset CapGusset { get; init; }
    }

    /// <summary>
    /// The joint of the beam with one column. Only the parts of its <see cref="Kind"/> are there; the others are null. Its holes are of the two pieces: they are said once.
    /// </summary>
    public sealed record SteelFrameJoint
    {
        public SteelFrameJointKind Kind { get; init; }

        /// <summary>What is left between the beam, or its plate, and the column; with web angles, what the section of the beam is short of them. Zero for a beam that goes over the column.</summary>
        public double Gap { get; init; }

        /// <summary>
        /// The stiffeners the joint asks for: of the column, in front of what pulls and what pushes, or of the web of a beam that goes over it. Null for none; a joint that lets the
        /// beam turn has none.
        /// </summary>
        public double? StiffenerThickness { get; init; }

        public SteelFrameEndPlate EndPlate { get; init; }

        public SteelFrameFlangePlates FlangePlates { get; init; }

        /// <summary>Of a shear tab, and of the plates of the flanges.</summary>
        public SteelFrameTab Tab { get; init; }

        public SteelFrameSeat Seat { get; init; }

        public SteelFrameBracket Bracket { get; init; }

        public SteelFrameWebAngles Angles { get; init; }

        public SteelFrameOver Over { get; init; }
    }

    /// <summary>
    /// How a column that is not under the beam ends: <see cref="Above"/> over the top of the beam or, without it, there, with a cap of <see cref="CapThickness"/>. One that goes on has
    /// the cap of its own, when it has one.
    /// </summary>
    public sealed record SteelFrameTop(double? Above, double CapThickness = 0)
    {
        public bool GoesOn => Above.HasValue;
    }

    /// <summary>A base only for this frame, instead of the one of its column, and its gussets in the flanges; null for none.</summary>
    public sealed record SteelFrameBase(SteelColumnBasePlate Plate, SteelColumnGusset Gusset = null);

    /// <summary>
    /// One side of the frame: its column, as it was when it was chosen (of a template of the drawing, or only a section of the catalog), how it ends, its base and its joint. All of it is
    /// said with the beam at the right of the column: the column at the right of the frame is the same, turned around.
    /// </summary>
    public sealed record SteelFrameSide
    {
        public SteelColumnContent Column { get; init; }

        public string ColumnTemplateId { get; init; }

        public string ColumnTemplateName { get; init; }

        public SteelFrameTop Top { get; init; }

        /// <summary>Null for the base of the column.</summary>
        public SteelFrameBase Base { get; init; }

        public SteelFrameJoint Joint { get; init; }
    }

    /// <summary>What makes two frames the same but for their span and their height: what a template of the drawing gives.</summary>
    public sealed record SteelFrameContent
    {
        /// <summary>Column A, at the left.</summary>
        public SteelFrameSide Left { get; init; }

        /// <summary>Column B, at the right.</summary>
        public SteelFrameSide Right { get; init; }

        /// <summary>The beam, as it was when it was chosen. The frame takes its section, its stiffeners and its holes; its ends are the ones of the joints.</summary>
        public SteelBeamContent Beam { get; init; }

        public string BeamTemplateId { get; init; }

        public string BeamTemplateName { get; init; }

        public SteelFrameSide SideAt(bool isRight) => isRight ? Right : Left;
    }

    /// <summary>
    /// A rigid frame. With <see cref="TemplateId"/> its content is the one of that template of the drawing: a frame written with another one does not keep it. How its span and its height
    /// are measured is of the frame, as they are.
    /// </summary>
    public sealed record SteelFrame
    {
        public string Name { get; init; } = string.Empty;

        public double Span { get; init; }

        public SteelFrameSpanMode SpanMode { get; init; }

        public double Height { get; init; }

        public SteelFrameHeightMode HeightMode { get; init; }

        public SteelFrameContent Content { get; init; } = new SteelFrameContent();

        public string TemplateId { get; init; }

        public string TemplateName { get; init; }
    }

    /// <summary>A template of the drawing for frames: a name for a content.</summary>
    public sealed record SteelFrameTemplate(string Id, string Name, SteelFrameContent Content);
}
