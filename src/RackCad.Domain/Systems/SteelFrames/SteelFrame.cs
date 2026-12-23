using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Domain.Systems.SteelFrames
{
    // I-88 (ADR-0087): a rigid frame: two columns and a beam, each one whole as its own page makes it (D-80). All of it is immutable and in inches. The frame only keeps which pieces
    // they are, the span and the height; the length of the beam, the height of each column, whether their joints agree, the views and the BOM are computed from it (SteelFrameParts in
    // Application). Heights go up from the underside of the base plates; seen from the front of the frame, X goes to the right, from the axis of column A, and Z to the front.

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

    /// <summary>
    /// One side of the frame: its column, whole, as it was when it was chosen: of a template of the drawing, or made for this frame. The column at the right of the frame is the same one
    /// turned around, so two equal columns have the same content.
    /// </summary>
    public sealed record SteelFrameSide
    {
        public SteelColumnContent Column { get; init; }

        public string ColumnTemplateId { get; init; }

        public string ColumnTemplateName { get; init; }

        /// <summary>What that template had when the column was taken from it, once the column was changed only for this frame; null while they are the same.</summary>
        public SteelColumnContent ColumnAsTaken { get; init; }

        /// <summary>It came from that template and was changed only for this frame: a newer template does not replace it.</summary>
        public bool IsColumnChanged => ColumnAsTaken != null;

        /// <summary>How much the column goes on over the top of the beam, when the column does not say it: one that says how far from its top the beam arrives says it.</summary>
        public double Above { get; init; }
    }

    /// <summary>What makes two frames the same but for their span and their height: what a template of the drawing gives.</summary>
    public sealed record SteelFrameContent
    {
        /// <summary>Column A, at the left.</summary>
        public SteelFrameSide Left { get; init; }

        /// <summary>Column B, at the right.</summary>
        public SteelFrameSide Right { get; init; }

        /// <summary>The beam, whole, as it was when it was chosen: with its ends, its gussets, its stiffeners and its holes.</summary>
        public SteelBeamContent Beam { get; init; }

        public string BeamTemplateId { get; init; }

        public string BeamTemplateName { get; init; }

        /// <summary>What that template had when the beam was taken from it, once the beam was changed only for this frame; null while they are the same.</summary>
        public SteelBeamContent BeamAsTaken { get; init; }

        /// <summary>It came from that template and was changed only for this frame.</summary>
        public bool IsBeamChanged => BeamAsTaken != null;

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
