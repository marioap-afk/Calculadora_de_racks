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
            : this(primaryOrigin, false, hasReinforcement, reinforcementOrigin, false)
        {
        }

        public DynamicDerivedPostPlacement(
            Point2D primaryOrigin,
            bool primaryMirroredX,
            bool hasReinforcement,
            Point2D reinforcementOrigin,
            bool reinforcementMirroredX)
        {
            PrimaryOrigin = primaryOrigin;
            PrimaryMirroredX = primaryMirroredX;
            HasReinforcement = hasReinforcement;
            ReinforcementOrigin = reinforcementOrigin;
            ReinforcementMirroredX = reinforcementMirroredX;
        }

        public Point2D PrimaryOrigin { get; }
        public bool HasReinforcement { get; }
        public Point2D ReinforcementOrigin { get; }

        /// <summary>
        /// The hand of each profile. Only a CLOSING post (<see cref="DynamicDerivedPostGeometry.ResolveClosing"/>) states it;
        /// a derived post leaves both false and its consumers keep the hand they always gave it.
        /// </summary>
        public bool PrimaryMirroredX { get; }

        /// <inheritdoc cref="PrimaryMirroredX"/>
        public bool ReinforcementMirroredX { get; }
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

        /// <summary>
        /// A formed CLOSING post (<see cref="DynamicDepthGeometry.ClosingPostSide"/>): built as the post of a reinforced
        /// cabecera is (<c>LateralHeaderLayoutBuilder</c>). The post stands with its origin ON the boundary, turned toward the
        /// separator it closes — mirrored when it closes the END of one —, so that no part of it passes the boundary; the
        /// reinforcement is mated at its FIN_POSTE, one profile further in, with the same hand.
        /// </summary>
        public static DynamicDerivedPostPlacement ResolveClosing(
            double boundaryX,
            bool closesTheEnd,
            bool reinforced,
            Point2D finPoste)
        {
            var sign = closesTheEnd ? -1.0 : 1.0;
            return new DynamicDerivedPostPlacement(
                new Point2D(boundaryX, 0.0),
                closesTheEnd,
                reinforced,
                new Point2D(boundaryX + sign * finPoste.X, finPoste.Y),
                closesTheEnd);
        }

        /// <summary>
        /// A structural CLOSING post: the same pair of CPS channels as a reinforced derived post
        /// (<see cref="ResolveStructural"/>), flanges meeting, moved whole inside the structure. The outer channel has its
        /// origin on the boundary, turned toward the separator; the other one is two flanges in, turned against it.
        /// </summary>
        internal static DynamicDerivedPostPlacement ResolveClosingStructural(RackCatalog catalog, string postId,
            double boundaryX, bool closesTheEnd, bool reinforced, string view)
        {
            var sign = closesTheEnd ? -1.0 : 1.0;
            var primary = new Point2D(boundaryX, 0.0);
            if (!reinforced)
            {
                return new DynamicDerivedPostPlacement(primary, closesTheEnd, false, primary, closesTheEnd);
            }

            var flange = FlangeEnd(catalog, postId, view);
            return new DynamicDerivedPostPlacement(primary, closesTheEnd, true,
                new Point2D(boundaryX + sign * 2.0 * flange, 0.0), !closesTheEnd);
        }

        /// <summary>
        /// The face a structural separator meets at a closing post: past the one channel, or past the pair. A structural
        /// separator spans between the faces of the posts it joins (<c>DynamicSeparatorGeometry.StructuralAt</c>).
        /// </summary>
        internal static double ClosingInnerFaceStructural(RackCatalog catalog, string postId,
            double boundaryX, bool closesTheEnd, bool reinforced, string view)
        {
            var depth = (reinforced ? 2.0 : 1.0) * FlangeEnd(catalog, postId, view);
            return closesTheEnd ? boundaryX - depth : boundaryX + depth;
        }

        private static double FlangeEnd(RackCatalog catalog, string postId, string view)
        {
            var flange = catalog?.ConnectionLayout.FindConnectionLayout(postId, StructuralCabeceraIds.FlangeEndPoint, view);
            if (flange?.LocalX is not > 0.0)
            {
                throw new StructuralSeparatorException("Falta el fin de patín del poste de cierre " + postId + " en " + view + ".");
            }

            return flange.LocalX;
        }
    }
}
