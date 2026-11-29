namespace RackCad.Domain.RackFrames
{
    /// <summary>
    /// The ONE rule for where a diagonal of a STRUCTURAL BOLTED cabecera starts (ADR-0053; Proposal I-72, A-8). The
    /// resolver that draws and counts it and the editor's elevation both read it from here, so they cannot alternate
    /// in opposite senses.
    ///
    /// It is deliberately NOT <see cref="BracingPanel.ResolveDiagonalDirection"/>, which is the rule of the formed
    /// cabecera and stays as it is: there "auto" makes the first panel rise left to right; here the first panel starts
    /// at the RIGHT post, and the panels alternate from it. An explicit direction is respected in both.
    /// </summary>
    public static class StructuralDiagonalRule
    {
        /// <summary>The post whose lattice plate the diagonal LEAVES from, at the panel's lower level.</summary>
        public static PostSide StartPost(BracingPanel panel)
        {
            switch (panel == null ? DiagonalDirection.AutoAlternating : panel.DiagonalDirection)
            {
                case DiagonalDirection.UpRight:
                    return PostSide.Left;
                case DiagonalDirection.UpLeft:
                    return PostSide.Right;
                default:
                    return panel != null && panel.Number % 2 == 0 ? PostSide.Left : PostSide.Right;
            }
        }

        /// <summary>The same rule as a direction: a diagonal that starts at the right post rises right to left.</summary>
        public static DiagonalDirection Direction(BracingPanel panel)
            => StartPost(panel) == PostSide.Right ? DiagonalDirection.UpLeft : DiagonalDirection.UpRight;
    }
}
