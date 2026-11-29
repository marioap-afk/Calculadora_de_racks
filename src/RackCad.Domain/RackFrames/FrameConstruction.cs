namespace RackCad.Domain.RackFrames
{
    /// <summary>
    /// How a cabecera is built. It is the ONE authority for which rules apply to a cabecera (ADR-0053): the formed
    /// rules and the structural rules never mix, and nothing infers the construction from the pieces.
    /// </summary>
    public enum FrameConstruction
    {
        /// <summary>Formed omega post with the celosía on the post's troqueles. An absent value means this.</summary>
        Formed = 0,

        /// <summary>Structural channel post with welded lattice plates and a bolted angle celosía.</summary>
        StructuralBolted = 1
    }
}
