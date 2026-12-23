using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Domain.Systems.PickTower
{
    // I-79 (Lote 16, ADR-0088): the steel of the tunnels of a tower, made of the rigid frames and the beams of the module of I-88. The tower keeps which
    // templates of the drawing it took, as they were then, and how they go in its tunnels; where each piece is, how long it is, its holes and its
    // stiffeners are computed from it (PickTowerSteelPlan in Application).

    /// <summary>What holds what stands over the central tunnel.</summary>
    public enum PickTowerTunnelSupport
    {
        /// <summary>A rigid frame in every line of posts, inside the tunnel, beside its edge posts, which stay.</summary>
        Frames = 0,

        /// <summary>A beam in every line of posts, from one edge post to the other.</summary>
        EdgeBeams = 1,
    }

    /// <summary>What the width of the central tunnel is measured between.</summary>
    public enum PickTowerTunnelMeasure
    {
        /// <summary>From one edge post to the other: the width the tower always had.</summary>
        Posts = 0,

        /// <summary>Between the columns of its frames: what is left to go through.</summary>
        InsideFrames = 1,
    }

    /// <summary>How a beam of the central tunnel arrives at the transfer frame of a tunnel across.</summary>
    public enum PickTowerTransferJoint
    {
        /// <summary>To the web, under its top flange: the beam and the posts over it go a little lower.</summary>
        Web = 0,

        /// <summary>Coped, with its top level with the one of the transfer frame.</summary>
        Coped = 1,
    }

    /// <summary>Whether the transfer frames keep the free height of the tunnels.</summary>
    public enum PickTowerTransferClear
    {
        /// <summary>Their beam is under the free height too: it may raise everything over the tunnels.</summary>
        Keep = 0,

        /// <summary>Under them there may be less free height, with a notice.</summary>
        Lower = 1,
    }

    /// <summary>A rigid frame of a template of the drawing, whole, as it was when the tower took it; with no template it is still the one it took.</summary>
    public sealed record PickTowerFrameChoice(string TemplateId, string TemplateName, SteelFrameContent Content);

    /// <summary>A beam of a template of the drawing, whole, as it was when the tower took it.</summary>
    public sealed record PickTowerBeamChoice(string TemplateId, string TemplateName, SteelBeamContent Content);

    /// <summary>
    /// The steel of one tunnel across: a rigid frame in every line of posts of its side, the transfer frame at the edge of the central tunnel, where the
    /// beams of the central one arrive, and the separators of frames between them.
    /// </summary>
    public sealed record PickTowerCrossSteel
    {
        public PickTowerFrameChoice Frame { get; init; }

        public PickTowerFrameChoice Transfer { get; init; }

        /// <summary>The separators of frames between two of its frames; 0: none.</summary>
        public int Ties { get; init; } = PickTowerSteel.DefaultTies;

        public PickTowerBeamChoice Tie { get; init; }

        public PickTowerTransferJoint Joint { get; init; }

        /// <summary>
        /// The beam template whose end the beams of the central tunnel have where they arrive at its transfer frame: its left end at side A, its right one at side B. Without
        /// one they keep the end of their joint with the column, which may not fit at the web of that frame.
        /// </summary>
        public PickTowerBeamChoice Tip { get; init; }

        /// <summary>
        /// How much lower than the others the beams of the central tunnel go in its lines, with what stands on them, when they arrive at the web of the
        /// transfer frame; 0 when they are coped. It comes from the flange of that frame and is computed with the tower (PickTowerSteelSizes): it is kept so
        /// the lines of posts know it without the catalog of sections.
        /// </summary>
        public double Drop { get; init; }
    }

    /// <summary>
    /// I-79 (Lote 16, ADR-0088): the steel of the tunnels: off in a tower from before, which keeps the place of its beams and draws none. Its
    /// <see cref="Cross"/> go with the tunnels across of the tower, one by one in their order; a tunnel with none takes the last one.
    /// </summary>
    public sealed record PickTowerSteel
    {
        /// <summary>The separators of frames a tunnel has when nobody says otherwise: the usual ones.</summary>
        public const int DefaultTies = 3;

        public static PickTowerSteel Off { get; } = new PickTowerSteel();

        public bool IsOn { get; init; }

        public PickTowerTunnelSupport Support { get; init; }

        /// <summary>The frame of the central tunnel, with <see cref="PickTowerTunnelSupport.Frames"/>.</summary>
        public PickTowerFrameChoice Frame { get; init; }

        /// <summary>Its beam, with <see cref="PickTowerTunnelSupport.EdgeBeams"/>.</summary>
        public PickTowerBeamChoice Beam { get; init; }

        public PickTowerTunnelMeasure Measure { get; init; }

        /// <summary>The width written between the columns of the frames, with <see cref="PickTowerTunnelMeasure.InsideFrames"/>: it stays when they change.</summary>
        public double InsideWidth { get; init; }

        /// <summary>The separators of frames of every front of the central tunnel; 0: none.</summary>
        public int Ties { get; init; } = DefaultTies;

        public PickTowerBeamChoice Tie { get; init; }

        public PickTowerTransferClear UnderTransfer { get; init; }

        public IReadOnlyList<PickTowerCrossSteel> Cross { get; init; } = Array.Empty<PickTowerCrossSteel>();

        /// <summary>The steel of the tunnel across of that place (0-based): its own, the last one, or an empty one.</summary>
        public PickTowerCrossSteel CrossAt(int index) =>
            Cross == null || Cross.Count == 0 || index < 0 ? new PickTowerCrossSteel() : Cross[Math.Min(index, Cross.Count - 1)] ?? new PickTowerCrossSteel();

        public bool Equals(PickTowerSteel other) => other != null && IsOn == other.IsOn && Support == other.Support && Equals(Frame, other.Frame) && Equals(Beam, other.Beam)
            && Measure == other.Measure && InsideWidth == other.InsideWidth && Ties == other.Ties && Equals(Tie, other.Tie) && UnderTransfer == other.UnderTransfer
            && PickTowerLists.Same(Cross, other.Cross);

        public override int GetHashCode() => HashCode.Combine(IsOn, Support, Frame, Beam, Measure, InsideWidth, Ties, HashCode.Combine(Tie, UnderTransfer, Cross?.Count ?? 0));
    }
}
