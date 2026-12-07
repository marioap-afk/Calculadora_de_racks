using RackCad.Application.Catalogs;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>Resolved origins for a post derived at the boundary between consecutive separators.</summary>
    public readonly struct DynamicDerivedPostPlacement
    {
        public DynamicDerivedPostPlacement(
            Point2D primaryOrigin,
            bool hasReinforcement,
            Point2D reinforcementOrigin)
        {
            PrimaryOrigin = primaryOrigin;
            HasReinforcement = hasReinforcement;
            ReinforcementOrigin = reinforcementOrigin;
        }

        public Point2D PrimaryOrigin { get; }
        public bool HasReinforcement { get; }
        public Point2D ReinforcementOrigin { get; }
    }

    /// <summary>
    /// Centers a derived reinforced post on its separator boundary. FIN_POSTE is the physical interface where the
    /// primary profile ends and the reinforcement begins, so that mate — not the primary origin — must coincide
    /// with the boundary. A non-reinforced post keeps its origin directly on the boundary.
    /// </summary>
    public static class DynamicDerivedPostGeometry
    {
        /// <summary>
        /// What a support of an intermediate larguero subtracts from its boundary to land on the ORIGIN of the primary profile
        /// of a reinforced derived post (I-72, decisions §38): the point of the post its construction names, on the row of the
        /// view of the intermediate larguero, where the formed rack always read it.
        /// <para>
        /// Formed: FIN_POSTE, the one <see cref="Resolve"/> places the post with. Structural: FIN_PATIN, the one
        /// <see cref="ResolveStructural"/> places the two channels with (the catalog gives its planta the value of its lateral).
        /// So the larguero and its post start on the same line.
        /// </para>
        /// <para>
        /// A bed of a two-sided Push Back that is drawn mirrored (side B, or a corrida from B to A) is the mirror image: its
        /// larguero lands as far AFTER the boundary, mirrored. In a structural rack that is the origin of the other channel of
        /// the pair, the one drawn mirrored (decisions §39).
        /// </para>
        /// </summary>
        public static Point2D PrimaryMate(DynamicRackSystem system, RackCatalog catalog, string postId)
            => system == null
                ? new Point2D(0.0, 0.0)
                : CatalogLookup.Local(
                    catalog,
                    postId,
                    HeaderConstructionRules.For(system.HeaderConstruction).ReinforcedPostMatePoint,
                    DynamicRackDefaults.IntermediateBeamView);

        internal static DynamicDerivedPostPlacement ResolveStructural(RackCatalog catalog, string postId,
            double boundaryX, bool reinforced, string view)
        {
            if (!reinforced)
            {
                return Resolve(boundaryX, false, default);
            }

            var flange = catalog.ConnectionLayout.FindConnectionLayout(postId, StructuralCabeceraIds.FlangeEndPoint, view);
            if (flange?.LocalX is not > 0.0)
            {
                throw new StructuralSeparatorException("Falta el fin de patín del poste derivado " + postId + " en " + view + ".");
            }
            return new DynamicDerivedPostPlacement(new Point2D(boundaryX - flange.LocalX, 0.0), true,
                new Point2D(boundaryX + flange.LocalX, 0.0));
        }

        public static DynamicDerivedPostPlacement Resolve(
            double boundaryX,
            bool reinforced,
            Point2D finPoste)
        {
            var boundary = new Point2D(boundaryX, 0.0);
            if (!reinforced)
            {
                return new DynamicDerivedPostPlacement(boundary, false, boundary);
            }

            var primary = new Point2D(boundary.X - finPoste.X, boundary.Y - finPoste.Y);
            return new DynamicDerivedPostPlacement(primary, true, boundary);
        }
    }
}
