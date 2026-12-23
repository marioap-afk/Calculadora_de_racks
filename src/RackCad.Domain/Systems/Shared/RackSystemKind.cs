namespace RackCad.Domain.Systems.Shared
{
    /// <summary>Type of rack system. Allows different systems to coexist in the model.</summary>
    public enum RackSystemKind
    {
        /// <summary>A standalone cabecera (header frame). Historical name; the on-disk library shows it as "Cabecera".</summary>
        Selective,
        PalletFlow,

        /// <summary>A selective PALLET RACK design (the whole rack, not just a header) — distinct from <see cref="Selective"/>.</summary>
        SelectiveRack,

        /// <summary>A flow bed ("cama de rodamiento").</summary>
        Cama,

        /// <summary>A larguero (beam) component (visual + BOM only).</summary>
        Larguero,

        /// <summary>A Push Back pallet-rack system (LIFO; load and unload from the same low end). New in I-18.</summary>
        PushBack,

        /// <summary>
        /// A Cantilever LINE: a sequence of stations sharing one column height, with the separators and braced
        /// panels between them. New in I-37D, and added at the END so the six values above keep their numbers.
        ///
        /// The persisted unit is the LINE and not a station. A station is not independently editable, insertable
        /// or duplicable, and per-station persistence would let a line's stations drift apart in the drawing
        /// while the design said they were one rack.
        /// </summary>
        Cantilever,

        /// <summary>
        /// A picking TOWER (I-79 Lote 4, ADR-0073): two blocks of lanes and a picking tunnel between them, saved as
        /// its cross-section. Added at the END so the seven values above keep their numbers; the NAME is frozen (the
        /// design file writes it by name).
        /// </summary>
        PickTower,

        /// <summary>
        /// A modular mezzanine: lines of cabeceras and largueros of rack that carry the floors, stored as ONE rack of the drawing (I-78 Lote 5,
        /// ADR-0077). Its number is written out: 7 is the picking tower of I-79, above.
        /// </summary>
        Mezzanine = 8,

        /// <summary>
        /// A loose steel beam: a section of the AISC catalog with the plates of its ends, its stiffeners and its gussets, stored as ONE rack of the drawing (I-88,
        /// ADR-0085). A column has a kind of its own.
        /// </summary>
        SteelBeam = 9,

        /// <summary>
        /// A loose steel column: a section of the AISC catalog with its base plate, its cap and what it has for the beams that arrive, stored as ONE rack of the drawing (I-88,
        /// ADR-0086).
        /// </summary>
        SteelColumn = 10,

        /// <summary>
        /// A rigid frame: two columns and a beam of the AISC catalog with their joints and their bases, stored as ONE rack of the drawing (I-88, ADR-0087).
        /// </summary>
        SteelFrame = 11
    }
}
