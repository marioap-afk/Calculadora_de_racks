using System;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// I-78: the rules of the sides of the larguero of a cell, in one place. What a value read from a document means, and what a mirror makes
    /// of it. Which views and pieces each side gives is said by the resolved level (<see cref="SelectiveLevel.HasFrontBeam"/>,
    /// <see cref="SelectiveLevel.HasBackBeam"/> and <see cref="SelectiveLevel.CarriesLoad"/>).
    /// </summary>
    public static class SelectiveBeamSidesRules
    {
        /// <summary>The sides a stored number names; anything this build does not know reads as both, which is what every older drawing shows.</summary>
        public static SelectiveBeamSides FromStored(int? stored)
            => stored.HasValue && Enum.IsDefined(typeof(SelectiveBeamSides), stored.Value) ? (SelectiveBeamSides)stored.Value : SelectiveBeamSides.Both;

        /// <summary>What the document stores for <paramref name="sides"/>: nothing for both, so a design without one side keeps its bytes.</summary>
        public static int? ToStored(SelectiveBeamSides sides) => sides == SelectiveBeamSides.Both || !Enum.IsDefined(typeof(SelectiveBeamSides), sides) ? (int?)null : (int)sides;

        /// <summary>
        /// The sides of a rack mirrored front to back (the front posts become the back ones): «solo adelante» becomes «solo atrás» and the other
        /// way round; both stay both. For a mirror of the rack (I-52, RACKMIRROR), which must swap the larguero of each side with it.
        /// </summary>
        public static SelectiveBeamSides Mirrored(SelectiveBeamSides sides)
            => sides switch
            {
                SelectiveBeamSides.Front => SelectiveBeamSides.Back,
                SelectiveBeamSides.Back => SelectiveBeamSides.Front,
                _ => SelectiveBeamSides.Both,
            };

        /// <summary>
        /// Mirrors <paramref name="cell"/> front to back in place: its sides, and its two largueros when the back one differs (I-75), so what was
        /// on the front posts goes to the back ones. The two share troquel, length, peralte and ménsula (<see cref="SelectiveBackBeam"/>), so the
        /// stack does not move. Nothing else of the cell changes. A back larguero of its own that the cell does not draw (one the
        /// <paramref name="catalog"/> refuses with the front one, <see cref="SelectiveBackBeam.Effective"/>) is not swapped: the front one
        /// still governs, as it did. Without a catalog nothing can be checked and its own one is swapped.
        /// </summary>
        public static void Mirror(SelectiveCell cell, RackCatalog catalog = null)
        {
            if (cell == null) return;
            cell.BeamSides = Mirrored(cell.BeamSides);
            var back = SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId);
            if (back == null || SelectiveBackBeam.Refusal(catalog, back, cell.BeamId, cell.BeamPeralte) != null) return;
            cell.BackBeamId = cell.BeamId;
            cell.BeamId = back;
        }
    }
}
