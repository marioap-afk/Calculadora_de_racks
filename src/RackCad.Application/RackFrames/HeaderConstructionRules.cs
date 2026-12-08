using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// What a cabecera construction MEANS to a rack system (I-72 A-7): where a larguero hooks on its post, the pitch
    /// of the punch grid of that post, its posts and its default base plate.
    /// <para>
    /// The systems (Selectivo, Dinámico, Push Back) ask here instead of deciding it again in each resolver and each
    /// builder with a comparison of the construction. A value that depends on the construction and is not here is
    /// added HERE, not as one more branch in a system file: <c>HeaderConstructionDispatchGuardTests</c> counts those
    /// branches and fails when they grow.
    /// </para>
    /// </summary>
    public sealed class HeaderConstructionRules
    {
        /// <summary>The point of the formed omega post where its profile ends and its reinforcement begins.</summary>
        private const string FormedReinforcementMate = "FIN_POSTE";

        /// <summary>The stop hole of the formed omega post, where the origin of a Selectivo tope goes.</summary>
        private const string FormedTopePostPoint = "TROQUEL_TOPE";

        /// <summary>The formed cabecera: omega post, larguero on <c>TROQUEL_LARGUERO</c>, the grid of the Selectivo.</summary>
        public static HeaderConstructionRules Formed { get; } = new HeaderConstructionRules(
            FrameConstruction.Formed, SelectiveRackDefaults.PostBeamPoint, SelectiveRackDefaults.TroquelPaso,
            reinforcementHasOwnBasePlate: true, hasRearTope: true, reinforcedPostMatePoint: FormedReinforcementMate,
            highEndBeamOnDerivedPostOrigin: false, selectiveTopePostPoint: FormedTopePostPoint, selectiveTopePieceMatePoint: null);

        /// <summary>The structural bolted cabecera (ADR-0053): CPS channel, larguero on <c>TROQUEL</c>, holes every 4 in.</summary>
        public static HeaderConstructionRules StructuralBolted { get; } = new HeaderConstructionRules(
            FrameConstruction.StructuralBolted, StructuralCabeceraIds.PostTroquel, StructuralCabeceraIds.PostPitch,
            reinforcementHasOwnBasePlate: false, hasRearTope: false, reinforcedPostMatePoint: StructuralCabeceraIds.FlangeEndPoint,
            highEndBeamOnDerivedPostOrigin: true, selectiveTopePostPoint: StructuralCabeceraIds.PostTroquel,
            selectiveTopePieceMatePoint: StructuralCabeceraIds.TopeTroquel);

        private HeaderConstructionRules(
            FrameConstruction construction, string postBeamPoint, double postPitch, bool reinforcementHasOwnBasePlate,
            bool hasRearTope, string reinforcedPostMatePoint, bool highEndBeamOnDerivedPostOrigin,
            string selectiveTopePostPoint, string selectiveTopePieceMatePoint)
        {
            Construction = construction;
            PostBeamPoint = postBeamPoint;
            PostPitch = postPitch;
            ReinforcementHasOwnBasePlate = reinforcementHasOwnBasePlate;
            HasRearTope = hasRearTope;
            ReinforcedPostMatePoint = reinforcedPostMatePoint;
            HighEndBeamOnDerivedPostOrigin = highEndBeamOnDerivedPostOrigin;
            SelectiveTopePostPoint = selectiveTopePostPoint;
            SelectiveTopePieceMatePoint = selectiveTopePieceMatePoint;
        }

        public static HeaderConstructionRules For(FrameConstruction construction)
            => construction == FrameConstruction.StructuralBolted ? StructuralBolted : Formed;

        public FrameConstruction Construction { get; }

        public bool IsStructural => Construction == FrameConstruction.StructuralBolted;

        /// <summary>The connection point of the post a larguero hooks on, and the base of its level grid.</summary>
        public string PostBeamPoint { get; }

        /// <summary>The vertical pitch (in) of the punch grid of the post.</summary>
        public double PostPitch { get; }

        /// <summary>
        /// Whether the reinforcement of a post a SYSTEM derives (the post between two consecutive separators of Dinámico
        /// and Push Back) stands on a base plate of its own, in the planta and in the BOM.
        /// <para>
        /// Formed: yes, as it always did — a plate under each of the two profiles. Structural: NO (I-72 A-9, Owner):
        /// the reinforcement is a second CPS channel on the base plate of its post, «como una cabecera reforzada», so
        /// the pair has ONE plate, the one of the post.
        /// </para>
        /// </summary>
        public bool ReinforcementHasOwnBasePlate { get; }

        /// <summary>
        /// Whether the catalog has the rear pallet stop of a rack whose posts are of this construction: the «tope
        /// posterior» of a Push Back and the «tope» of a Selectivo, which are the same family of <c>seguridad.csv</c>.
        /// <para>
        /// Formed: yes — the topes of <c>seguridad.csv</c>, on the TROQUEL_SEPARADOR / TROQUEL_TOPE of the omega post.
        /// Structural: NOT YET (I-72 A-10, Owner 2026-12-03): «El tope para cabecera estructural es uno especial, aún no
        /// añado ese bloque pero va en el troquel». The topes of the catalog are not for a CPS post and the structural
        /// one has no block and no row, so a rack of structural cabeceras places NO rear stop: none drawn, none counted.
        /// When that piece exists it hooks on the <c>TROQUEL</c> of the post (<see cref="PostBeamPoint"/>) and this
        /// answer changes with it.
        /// </para>
        /// <para>
        /// I-72 A-11 (Owner 2026-12-04, «Sí, aplica ya H-6»): the Selectivo asked the same question
        /// (<c>SelectiveTopePlan.Available</c>), as the Push Back does since A-10 (<c>PushBackRearTopeBuilder.Available</c>).
        /// I-72 A-15 (Owner 2026-12-08): the poste tope goes on a CPS post by a point of its own, so the Selectivo asks
        /// <see cref="SelectiveTopePieceMatePoint"/> instead; this answer is the Push Back's alone and does not change.
        /// </para>
        /// </summary>
        public bool HasRearTope { get; }

        /// <summary>
        /// The connection point of the post that tells where the primary profile of a REINFORCED post a system derives starts:
        /// that far before the boundary between its two separators.
        /// <para>
        /// Formed: <c>FIN_POSTE</c>, where the omega post ends and its reinforcement begins. Structural: <c>FIN_PATIN</c>, the
        /// end of the flange of the channel — the two channels meet flange to flange on that boundary (I-72 A-9).
        /// </para>
        /// <para>
        /// I-72, decisions §38 (Owner 2026-12-07: «En el intermedio, se debe de corregir llevándolo al inicio del poste, el
        /// orígen»): the intermediate larguero of that post goes on the origin of the post, so its supports ask HERE for the
        /// point. They named <c>FIN_POSTE</c> themselves, which a channel does not have, and the larguero of a structural
        /// reinforced post stayed on the boundary.
        /// </para>
        /// </summary>
        public string ReinforcedPostMatePoint { get; }

        /// <summary>
        /// Whether the high-end larguero of a Push Back bed («el de salida», the one of round holes) that ends on a REINFORCED
        /// post the system derives goes on the ORIGIN of that post, as the intermediate larguero of that post does, instead of
        /// on the boundary between its two separators.
        /// <para>
        /// Formed: NO, as it always did — on the boundary the reinforcement of the omega post begins, and the larguero stands
        /// on it. Structural: YES (I-72 A-14, Owner 2026-12-07: «Sí, al origen»): on that boundary the two channels meet flange
        /// to flange, so a larguero there covered the reinforcement channel and stuck out of the pair.
        /// </para>
        /// </summary>
        public bool HighEndBeamOnDerivedPostOrigin { get; }

        /// <summary>
        /// The point of the post a Selectivo tope is anchored on, and the base of its grid (<see cref="PostPitch"/>).
        /// <para>
        /// Formed: <c>TROQUEL_TOPE</c>, the stop hole of the omega post. Structural (I-72 A-15, Owner 2026-12-08, decisions §45): the
        /// <c>TROQUEL</c> of the CPS post, the one the larguero hangs from.
        /// </para>
        /// </summary>
        public string SelectiveTopePostPoint { get; }

        /// <summary>
        /// The point of the TOPE PIECE that goes on <see cref="SelectiveTopePostPoint"/>; null when the tope goes by its origin.
        /// <para>
        /// Formed: null — the topes of the catalog have their origin on the stop hole of the omega post. Structural (I-72 A-15,
        /// Owner 2026-12-08: «De acuerdo, te paso el X,Y de cada vista y los agregas en los csv»): <c>TROQUEL_ESTRUCTURAL</c>.
        /// The block of the poste tope keeps its origin for the formed post, and the catalog gives this point of its own for a CPS
        /// post. A tope variant without it in its three views does not go on a structural cabecera.
        /// </para>
        /// </summary>
        public string SelectiveTopePieceMatePoint { get; }

        /// <summary>The posts of the catalog a cabecera of this construction may name.</summary>
        public IReadOnlyList<ProfileCatalogEntry> Posts(RackCatalog catalog) => RackHeaderPosts.For(catalog, Construction);

        /// <summary>The base plate of the standard cabecera of this construction: its template for the structural one, the catalog default for the formed one.</summary>
        public string DefaultBasePlateId(RackCatalog catalog)
            => IsStructural ? SystemCabecera.DefaultTemplate(catalog)?.BasePlate : catalog?.Defaults?.BasePlate;
    }
}
