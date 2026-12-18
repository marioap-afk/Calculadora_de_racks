namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2 (ADR-0072): the default measures of the pieces of access and edge that a mezzanine and a picking tower share (barandal,
    /// escalera, escala marina, piso por paneles y puerta de tarima), in inches and in ONE place, with the norm each one comes from. They are
    /// defaults: a page can change the ones it offers, and the rules of each piece say when a value goes past what the norm allows.
    /// <para>
    /// Sources (references for the defaults, not a structural calculation, which the Owner deferred): OSHA 29 CFR 1910.23 (escalas),
    /// 1910.25 (escaleras) and 1910.29 (barandales); NOM-001-STPS-2008 §7.5 (escaleras), §7.7 (escalas) and §7.8 (barandales); and the IBC
    /// §1011 (escaleras de un edificio ocupado), the stricter of the three for the steps, which is why its numbers are the defaults.
    /// </para>
    /// </summary>
    public static class AccessStandards
    {
        // ------------------------------------------------------------------ barandal (OSHA 1910.29(b); NOM-001-STPS §7.8)

        /// <summary>Height of the top rail over the walking surface: 42" (OSHA 1910.29(b)(1): 42" ± 3"; NOM: 90 cm ± 10 cm).</summary>
        public const double GuardrailHeight = 42.0;

        /// <summary>How far the top rail may go from <see cref="GuardrailHeight"/> (OSHA 1910.29(b)(1)).</summary>
        public const double GuardrailHeightTolerance = 3.0;

        /// <summary>Height of the intermediate rail: half of the top one (OSHA 1910.29(b)(2)).</summary>
        public const double MidrailHeight = 21.0;

        /// <summary>Height of the toeboard: 4" (OSHA 1910.29(k)(1): at least 3.5").</summary>
        public const double ToeboardHeight = 4.0;

        /// <summary>
        /// The longest span between two posts of a barandal: 72" (6 ft). A detail decision of the session, on the safe side of the 6 to 8 ft
        /// usual in the catalogues of the trade; a page may change it.
        /// </summary>
        public const double GuardrailPostSpacing = 72.0;

        /// <summary>Past this span between posts the rules warn: 96" (8 ft), the longest usual in the trade.</summary>
        public const double GuardrailPostSpacingWarning = 96.0;

        // ------------------------------------------------------------------ escalera (IBC §1011; OSHA 1910.25; NOM-001-STPS §7.5)

        /// <summary>Default highest riser: 7" (IBC §1011.5.2). The stair takes as many risers as it needs to stay under it.</summary>
        public const double StairMaxRiser = 7.0;

        /// <summary>Default tread depth: 11" (IBC §1011.5.2).</summary>
        public const double StairTread = 11.0;

        /// <summary>No riser of a stair may pass 9.5" (OSHA 1910.25(c)(2)).</summary>
        public const double StairRiserLimit = 9.5;

        /// <summary>No tread may be shorter than 9.5" (OSHA 1910.25(c)(3)).</summary>
        public const double StairTreadLimit = 9.5;

        /// <summary>Default clear width of a stair: 36" (IBC §1011.2, the narrowest it allows).</summary>
        public const double StairWidth = 36.0;

        /// <summary>No stair may be narrower than 22" (OSHA 1910.25(c)(4); NOM-001-STPS §7.5: 56 cm).</summary>
        public const double StairWidthLimit = 22.0;

        /// <summary>The highest rise of one flight: 144" (12 ft) between landings (IBC §1011.8).</summary>
        public const double StairMaxFlightRise = 144.0;

        /// <summary>The flattest and the steepest angle of a stair (OSHA 1910.25(c)(1): 30° to 50°).</summary>
        public const double StairMinAngle = 30.0;

        public const double StairMaxAngle = 50.0;

        /// <summary>Height of the handrail of a stair over the nose of a step: 36" (IBC §1014.2: 34" to 38").</summary>
        public const double StairHandrailHeight = 36.0;

        /// <summary>The depth of a landing is the width of the stair, but at least this and never more than <see cref="LandingMaxDepth"/> (IBC §1011.6).</summary>
        public const double LandingMinDepth = 36.0;

        public const double LandingMaxDepth = 48.0;

        // ------------------------------------------------------------------ escala marina (OSHA 1910.23; NOM-001-STPS §7.7)

        /// <summary>Default clear width of a fixed ladder: 18" (OSHA 1910.23 asks at least 16"; NOM-001-STPS: 40 cm).</summary>
        public const double LadderWidth = 18.0;

        /// <summary>No fixed ladder may be narrower than 16" (OSHA 1910.23).</summary>
        public const double LadderWidthLimit = 16.0;

        /// <summary>The widest spacing between rungs: 12" (OSHA 1910.23(b): 10" to 14").</summary>
        public const double LadderRungSpacing = 12.0;

        /// <summary>How far the side rails go above the landing: 42" (OSHA 1910.23(d)(3)).</summary>
        public const double LadderRailExtension = 42.0;

        /// <summary>The cage starts 2.00 m above the floor (NOM-001-STPS §7.7.1), 78.75".</summary>
        public const double LadderCageStart = 78.75;

        /// <summary>The widest spacing between two hoops of the cage: 48" (a detail decision of the session).</summary>
        public const double LadderHoopSpacing = 48.0;

        // ------------------------------------------------------------------ puerta de tarima, piso y altura libre

        /// <summary>Default clear opening of a pallet gate: 60", for a 48" x 40" pallet with room on both sides.</summary>
        public const double PalletGateWidth = 60.0;

        /// <summary>Default panel of a floor: 96" x 48" (a 4 x 8 ft board, the commonest).</summary>
        public const double DeckPanelLength = 96.0;

        public const double DeckPanelWidth = 48.0;

        /// <summary>The lowest clear height under a floor where people walk: 2.00 m (NOM-001-STPS §7.8.1), 78.75".</summary>
        public const double MinHeadroom = 78.75;

        /// <summary>One millimetre: what two measures may differ and still be the same (a post at a corner of two sides, an opening that ends at a corner).</summary>
        public const double Tolerance = 0.04;
    }
}
