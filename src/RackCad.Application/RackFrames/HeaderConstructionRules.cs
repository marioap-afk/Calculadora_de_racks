using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Geometry;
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
            reinforcementHasOwnBasePlate: true, reinforcedPostMatePoint: FormedReinforcementMate,
            highEndBeamOnDerivedPostOrigin: false, topePostPoint: FormedTopePostPoint, topePieceMatePoint: null);

        /// <summary>The structural bolted cabecera (ADR-0053): CPS channel, larguero on <c>TROQUEL</c>, holes every 4 in.</summary>
        public static HeaderConstructionRules StructuralBolted { get; } = new HeaderConstructionRules(
            FrameConstruction.StructuralBolted, StructuralCabeceraIds.PostTroquel, StructuralCabeceraIds.PostPitch,
            reinforcementHasOwnBasePlate: false, reinforcedPostMatePoint: StructuralCabeceraIds.FlangeEndPoint,
            highEndBeamOnDerivedPostOrigin: true, topePostPoint: StructuralCabeceraIds.PostTroquel,
            topePieceMatePoint: StructuralCabeceraIds.TopeTroquel);

        private HeaderConstructionRules(
            FrameConstruction construction, string postBeamPoint, double postPitch, bool reinforcementHasOwnBasePlate,
            string reinforcedPostMatePoint, bool highEndBeamOnDerivedPostOrigin, string topePostPoint, string topePieceMatePoint)
        {
            Construction = construction;
            PostBeamPoint = postBeamPoint;
            PostPitch = postPitch;
            ReinforcementHasOwnBasePlate = reinforcementHasOwnBasePlate;
            ReinforcedPostMatePoint = reinforcedPostMatePoint;
            HighEndBeamOnDerivedPostOrigin = highEndBeamOnDerivedPostOrigin;
            TopePostPoint = topePostPoint;
            TopePieceMatePoint = topePieceMatePoint;
        }

        public static HeaderConstructionRules For(FrameConstruction construction)
            => construction == FrameConstruction.StructuralBolted ? StructuralBolted : Formed;

        public FrameConstruction Construction { get; }

        public bool IsStructural => Construction == FrameConstruction.StructuralBolted;

        /// <summary>
        /// I-75: whether a post of this cabecera can rise above it as the railing post of a mezzanine (a longer piece of the same post).
        /// Formed: yes, the omega post is cut to length. Structural: no, not offered.
        /// </summary>
        public bool HasRailingPosts => !IsStructural;

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): whether a cabecera template with a peralte of its own gives it to the posts of a rack of this cabecera.
        /// Formed: yes. Structural: no, the peralte is the channel of the post each rack puts.
        /// </summary>
        public bool TemplateGivesPostPeralte => !IsStructural;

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
        /// The point of the post a tope is anchored on, and the base of its grid (<see cref="PostPitch"/>).
        /// <para>
        /// Formed: <c>TROQUEL_TOPE</c>, the stop hole of the omega post, where a Selectivo tope goes; the rear tope of a formed
        /// Push Back keeps its own point in each view (<c>PushBackRearTopeBuilder.AnchorPoint</c>, Owner 2026-07-24). Structural
        /// (I-72 A-15, Owner 2026-12-08, decisions §45; the rear tope of the Push Back since A-16, decisions §46): the
        /// <c>TROQUEL</c> of the CPS post, the one the larguero hangs from, in every view.
        /// </para>
        /// </summary>
        public string TopePostPoint { get; }

        /// <summary>
        /// The point of the TOPE PIECE that goes on <see cref="TopePostPoint"/>; null when the tope goes by its origin.
        /// <para>
        /// Formed: null — the topes of the catalog have their origin on the stop hole of the omega post. Structural (I-72 A-15,
        /// Owner 2026-12-08: «De acuerdo, te paso el X,Y de cada vista y los agregas en los csv»): <c>TROQUEL_ESTRUCTURAL</c>.
        /// The block of the poste tope keeps its origin for the formed post, and the catalog gives this point of its own for a CPS
        /// post. A tope piece without it in its three views does not go on a structural cabecera (<see cref="TopeFits"/>).
        /// </para>
        /// <para>
        /// It replaced the flag <c>HasRearTope</c> of A-10 (Owner 2026-12-03: «El tope para cabecera estructural es uno especial, aún
        /// no añado ese bloque pero va en el troquel»), which said that a rack of structural cabeceras placed no tope at all: the
        /// Selectivo since A-15 and the rear tope of the Push Back since A-16 (Owner 2026-12-08: «Funciona bien, falta agregarlo al
        /// pushback») place one when its piece fits.
        /// </para>
        /// </summary>
        public string TopePieceMatePoint { get; }

        /// <summary>
        /// I-72 A-15 and A-16 — whether the tope piece <paramref name="pieceId"/> goes on a post of this construction. Every piece
        /// goes on a formed post, by its origin. On a structural one, only a piece the catalog gives <see cref="TopePieceMatePoint"/>
        /// in the three views a tope is drawn in: the rule comes from the catalog, not from an id written in the code. The
        /// Selectivo and the Push Back ask here, so that they cannot answer differently.
        /// </summary>
        public bool TopeFits(RackCatalog catalog, string pieceId)
        {
            if (TopePieceMatePoint == null)
            {
                return true;
            }

            if (catalog?.ConnectionLayout == null || string.IsNullOrWhiteSpace(pieceId))
            {
                return false;
            }

            var id = pieceId.Trim();
            return TopeViews.All(view => catalog.ConnectionLayout.FindConnectionLayout(id, TopePieceMatePoint, view) != null);
        }

        /// <summary>
        /// I-72 A-15 and A-16 — where a tope instance of <paramref name="pieceId"/> goes so that its point lands on
        /// <paramref name="mate"/>, the point of the post in <paramref name="view"/>. Formed: the mate itself (the tope goes by its
        /// origin). Structural: the mate less the <c>TROQUEL_ESTRUCTURAL</c> of the piece, mirrored with the instance, so that the
        /// point stays on the troquel.
        /// </summary>
        public Point2D TopeInsertion(RackCatalog catalog, string pieceId, string view, Point2D mate, bool mirroredX)
        {
            if (TopePieceMatePoint == null)
            {
                return mate;
            }

            var local = CatalogLookup.Local(catalog, pieceId, TopePieceMatePoint, view);
            return new Point2D(mate.X - (mirroredX ? -local.X : local.X), mate.Y - local.Y);
        }

        // The three views a tope is drawn in; a piece goes on a structural post only with its point in all of them.
        private static readonly string[] TopeViews = { "LATERAL", "PLANTA", "FRONTAL" };

        /// <summary>The posts of the catalog a cabecera of this construction may name.</summary>
        public IReadOnlyList<ProfileCatalogEntry> Posts(RackCatalog catalog) => RackHeaderPosts.For(catalog, Construction);

        /// <summary>The base plate of the standard cabecera of this construction: its template for the structural one, the catalog default for the formed one.</summary>
        public string DefaultBasePlateId(RackCatalog catalog)
            => IsStructural ? SystemCabecera.DefaultTemplate(catalog)?.BasePlate : catalog?.Defaults?.BasePlate;
    }
}
