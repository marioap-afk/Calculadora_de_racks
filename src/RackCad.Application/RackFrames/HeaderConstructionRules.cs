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
        /// <summary>The formed cabecera: omega post, larguero on <c>TROQUEL_LARGUERO</c>, the grid of the Selectivo.</summary>
        public static HeaderConstructionRules Formed { get; } = new HeaderConstructionRules(
            FrameConstruction.Formed, SelectiveRackDefaults.PostBeamPoint, SelectiveRackDefaults.TroquelPaso,
            reinforcementHasOwnBasePlate: true);

        /// <summary>The structural bolted cabecera (ADR-0053): CPS channel, larguero on <c>TROQUEL</c>, holes every 4 in.</summary>
        public static HeaderConstructionRules StructuralBolted { get; } = new HeaderConstructionRules(
            FrameConstruction.StructuralBolted, StructuralCabeceraIds.PostTroquel, StructuralCabeceraIds.PostPitch,
            reinforcementHasOwnBasePlate: false);

        private HeaderConstructionRules(
            FrameConstruction construction, string postBeamPoint, double postPitch, bool reinforcementHasOwnBasePlate)
        {
            Construction = construction;
            PostBeamPoint = postBeamPoint;
            PostPitch = postPitch;
            ReinforcementHasOwnBasePlate = reinforcementHasOwnBasePlate;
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

        /// <summary>The posts of the catalog a cabecera of this construction may name.</summary>
        public IReadOnlyList<ProfileCatalogEntry> Posts(RackCatalog catalog) => RackHeaderPosts.For(catalog, Construction);

        /// <summary>The base plate of the standard cabecera of this construction: its template for the structural one, the catalog default for the formed one.</summary>
        public string DefaultBasePlateId(RackCatalog catalog)
            => IsStructural ? SystemCabecera.DefaultTemplate(catalog)?.BasePlate : catalog?.Defaults?.BasePlate;
    }
}
