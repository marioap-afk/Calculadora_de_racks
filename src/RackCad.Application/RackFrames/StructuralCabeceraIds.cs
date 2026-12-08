namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// Connection-point ids the STRUCTURAL BOLTED cabecera is anchored on (ADR-0053) — the counterpart of
    /// <see cref="CatalogIds"/> for the formed one. They are constants of the structural rule, not data a document may
    /// change: a panel that names other points does not resolve.
    /// </summary>
    public static class StructuralCabeceraIds
    {
        internal const string Separator = "SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14";
        internal const string SeparatorPlatePeralte = "Distance1";
        internal const string PostTroquel = "TROQUEL";
        internal const double PostPitch = 4.0;
        internal const string SelectiveBeam = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        internal const string RoundBeamBracket = "MENSULA_TROQUEL_REDONDO_CAL_10";

        internal const string DefaultPost = "POSTE_CPS_3_X_5.21_TROQUEL_REDONDO";
        internal const string FourInchPost = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";
        internal const string TwoInchAngle = "CELOSIA_ANGULO_2_X_2_1_8";

        /// <summary>Where the web of the channel ends; the lattice plate is welded there on a plain post.</summary>
        public const string WebEndPoint = "FIN_ALMA";

        /// <summary>Where the flange ends; a reinforcement (a second, mirrored channel) mates there.</summary>
        public const string FlangeEndPoint = "FIN_PATIN";

        /// <summary>First hole of the lattice plate (LATERAL): both ends of a travesaño, and the END of a diagonal.</summary>
        public const string PlateFirstHole = "TROQUEL_CELOSIA_1";

        /// <summary>Second hole of the lattice plate (LATERAL): the START of a diagonal.</summary>
        public const string PlateSecondHole = "TROQUEL_CELOSIA_2";

        /// <summary>The single point the lattice plate declares in PLANTA, where its two holes overlap.</summary>
        public const string PlatePlantaHole = "TROQUEL_CELOSIA";

        /// <summary>The hole a celosía member is inserted by.</summary>
        public const string MemberHole = "CELOSIA";

        /// <summary>
        /// The point of a TOPE that goes into the <see cref="PostTroquel"/> of a structural post (I-72 A-15, decisions §45). A
        /// tope variant goes on a structural cabecera only when the catalog gives it this point in its three views.
        /// </summary>
        public const string TopeTroquel = "TROQUEL_ESTRUCTURAL";

        /// <summary>The base plate's mate onto the post origin.</summary>
        public const string BasePlateMount = "MONTAJE_POSTE";

        public const string DiagonalStartPoint = PlateSecondHole;
        public const string DiagonalEndPoint = PlateFirstHole;
    }
}
