using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Application.Systems.PushBack
{
    /// <summary>
    /// Canonical resolvers for the Push Back high-end (rear) beam across views: its PERALTE, and where it is drawn when its
    /// bed ends on a reinforced derived post.
    /// </summary>
    public static class PushBackHighEndBeamGeometry
    {
        /// <summary>
        /// The X where the high-end larguero of a bed that ENDS on the module boundary <paramref name="boundaryX"/> is drawn,
        /// in the frame of <paramref name="structure"/>.
        /// <para>
        /// It is the boundary itself, as it always was, except in ONE case (I-72 A-14, Owner 2026-12-07: «Sí, al origen»): a
        /// rack whose construction asks for it (<see cref="HeaderConstructionRules.HighEndBeamOnDerivedPostOrigin"/>, the
        /// structural one) and a boundary where the structure derives a REINFORCED post. There the larguero goes on the origin
        /// of the primary profile of that post: one flange before the boundary, where the intermediate largueros of that post
        /// already go (decisions §38). The same <see cref="DynamicDerivedPostGeometry"/> answers for both.
        /// </para>
        /// <para>
        /// The boundary stays the IDENTITY of the high end: the hand of the larguero, the supports of the bed, its commercial
        /// length and the cut where it shows are asked by the boundary (<see cref="PushBackCellDepth.RearX"/>), never by this X.
        /// A bed that is drawn mirrored is built in its own frame and reflected, so there this lands one flange AFTER the
        /// boundary, on the origin of the channel that is drawn mirrored.
        /// </para>
        /// </summary>
        public static double OriginX(DynamicRackSystem structure, RackCatalog catalog, double boundaryX)
        {
            if (structure == null
                || !structure.DerivedPostReinforced
                || !HeaderConstructionRules.For(structure.HeaderConstruction).HighEndBeamOnDerivedPostOrigin
                || !structure.GetDerivedPostOffsets().Any(offset => Math.Abs(offset - boundaryX) <= PushBackBedSpan.Tolerance))
            {
                return boundaryX;
            }

            var primaryMate = DynamicDerivedPostGeometry.PrimaryMate(
                structure, catalog, DynamicFrontGeometry.PostId(structure, catalog));
            return DynamicDerivedPostGeometry.Resolve(boundaryX, true, primaryMate).PrimaryOrigin.X;
        }

        /// <summary>
        /// The ENVELOPING high-end beam PERALTE for a front's planta line. The planta collapses every load level of a
        /// front onto one plan line, so it must carry the enveloping (maximum) rear peralte among the front's levels —
        /// the same enveloping principle the existing plantas use — not just level 0.
        /// </summary>
        public static double PlantaPeralte(PushBackSystem system, int frontIndex)
        {
            var fronts = system?.Structure?.Fronts;
            if (fronts == null || frontIndex < 0 || frontIndex >= fronts.Count)
            {
                return PushBackDefaults.HighEndBeamDefaultPeralte;
            }

            // A blank front has no level to envelope (I-33); the caller only reaches this for a front that produced a
            // rear beam, so the explicit default below is the safe answer rather than a dormant level's peralte.
            var levelCount = DynamicFrontActivation.EffectiveLoadLevels(fronts[frontIndex]);
            var max = 0.0;
            for (var level = 0; level < levelCount; level++)
            {
                max = Math.Max(max, system.HighEndBeamPeralteAt(frontIndex, level));
            }

            return max > 0.0 ? max : PushBackDefaults.HighEndBeamDefaultPeralte;
        }
    }
}
