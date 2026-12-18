namespace RackCad.Domain.Systems.Selective
{
    /// <summary>
    /// I-78: which sides of a cell carry a larguero. A mezzanine deck needs a level with the larguero on ONE side only: the side of a rack
    /// that gives to a floor over the aisle carries it, the other side needs none (it gives to a wall, to another structure, or to nothing).
    /// The numbers are what the document stores (<c>SelectiveCellDocument.BeamSides</c>); <see cref="Both"/> is never written, so a design
    /// made before this field keeps its bytes.
    /// </summary>
    public enum SelectiveBeamSides
    {
        /// <summary>The front and the back larguero: what every cell had before this field.</summary>
        Both = 0,

        /// <summary>Only the front larguero (the one on the front posts of the fondo).</summary>
        Front = 1,

        /// <summary>Only the back larguero (the one on the back posts of the fondo).</summary>
        Back = 2,
    }

    /// <summary>I-78: the one rule of what the sides of a larguero mean for the load, shared by the drawing, the BOM and the window.</summary>
    public static class SelectiveBeamSidesFacts
    {
        /// <summary>
        /// A level carries load (pallets, parrilla, tope) only with the larguero on both sides; with one side it is the edge of a deck, not a
        /// level of pallets.
        /// </summary>
        public static bool CarriesLoad(this SelectiveBeamSides sides) => sides == SelectiveBeamSides.Both;
    }
}
