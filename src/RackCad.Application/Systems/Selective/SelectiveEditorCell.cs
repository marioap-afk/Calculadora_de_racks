using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// One editable matrix cell of the selective editor (a bay's level): its pallet (frente/alto), how many pallets sit
    /// side by side, the beam and its peralte, plus optional manual overrides. This is the UI-facing edit model the
    /// advanced editor mutates; <see cref="SelectiveEditorState.BuildBayDesigns"/> turns it into the domain
    /// <see cref="SelectiveCell"/> the resolver consumes. Extracted verbatim from the private <c>Cell</c> of
    /// <c>RackSelectiveWindow</c> (initiative I-20) so the matrix model and its operations become pure and testable.
    /// </summary>
    public sealed class SelectiveEditorCell
    {
        public double Frente = 42.0;
        public double Alto = 60.0;
        public int PalletCount = 2;
        public string BeamId;

        /// <summary>I-75: the back larguero when it differs from the front one; null = the same as the front.</summary>
        public string BackBeamId;

        /// <summary>I-78: the sides that carry a larguero; <see cref="SelectiveBeamSides.Both"/> is what every cell had before it.</summary>
        public SelectiveBeamSides BeamSides;

        /// <summary>ID2: this cell is left without its pallets in the drawing (<see cref="SelectiveCell.HidePallets"/>).</summary>
        public bool HidePallets;

        public double BeamPeralte = SelectiveRackDefaults.DefaultBeamPeralte;

        /// <summary>Optional manual overrides (null = auto): larguero length and the clear below this level.</summary>
        public double? BeamLength;
        public double? Clear;

        public bool HasOverride => BeamLength.HasValue || Clear.HasValue;

        /// <summary>
        /// I-76: the frente template of the frente of this cell. Every cell of a frente that uses one carries its id (a column is one list of
        /// cells, so the id travels with every copy of the column); the frente uses it while all its cells carry it and the link holds.
        /// </summary>
        public string FrenteTemplateId;

        /// <summary>I-76: the level template of this cell, or null.</summary>
        public string NivelTemplateId;

        public SelectiveEditorCell Clone() => (SelectiveEditorCell)MemberwiseClone();

        public void CopyFrom(SelectiveEditorCell other)
        {
            Frente = other.Frente;
            Alto = other.Alto;
            PalletCount = other.PalletCount;
            BeamId = other.BeamId;
            // I-75: the back larguero is NOT copied. CopyFrom applies the values of the classic cell editor, which has no back
            // larguero field, so a classic edit must keep each target's own instead of clearing it. Clone() copies it.
            // I-78: nor the sides of the larguero, for the same reason: the classic editor has no such field, so each target keeps its own.
            // ID2: nor whether its pallets are drawn, for the same reason.
            // I-76: nor the links of the templates: a cell that takes other values stops being what its template gives, and the rule of the
            // link (SelectiveSystemTemplates.Holds) leaves it as its own.
            BeamPeralte = other.BeamPeralte;
            BeamLength = other.BeamLength;
            Clear = other.Clear;
        }
    }
}
