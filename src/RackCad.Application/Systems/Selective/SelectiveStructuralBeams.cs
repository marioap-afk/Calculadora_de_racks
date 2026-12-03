using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The larguero of a front that has a structural bolted cabecera at one end or at both (I-72 A-7).
    /// <para>
    /// The rule is the one the Owner agreed for the systems (decisions §20 and the scope of A-6): on such a front the
    /// DEFAULT larguero is the one of troquel redondo, the default applies to the levels that name none, and a
    /// larguero that was chosen is VALIDATED against the anchors of the front. It is never replaced: a chosen
    /// larguero whose ménsula is not the one of troquel redondo stops the output with its reason, in the drawing, in
    /// the BOM and at the output gate alike.
    /// </para>
    /// </summary>
    public static class SelectiveStructuralBeams
    {
        /// <summary>The larguero such a front proposes: the one the Owner named in the scope of A-6.</summary>
        public static string DefaultBeamId => StructuralCabeceraIds.SelectiveBeam;

        /// <summary>True when the ménsula of that larguero is the one that bolts to a structural post.</summary>
        public static bool Connects(RackCatalog catalog, string beamId)
        {
            if (string.IsNullOrWhiteSpace(beamId))
            {
                return false;
            }

            var profile = catalog?.BeamProfiles?.FirstOrDefault(beam => beam != null
                && string.Equals(beam.Id?.Trim(), beamId.Trim(), StringComparison.OrdinalIgnoreCase));
            return string.Equals(profile?.Mensula?.Trim(), StructuralCabeceraIds.RoundBeamBracket, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Why the rack cannot be produced because of a larguero, with its fondo and its front; null when every larguero connects.</summary>
        public static string BlockReason(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null)
            {
                return null;
            }

            var fondos = SelectiveDepthLayout.Count(system);
            for (var fondo = 0; fondo < fondos; fondo++)
            {
                var index = fondo;
                var reason = BlockReason(
                    SelectiveDepthLayout.BaysOfFondo(system, fondo),
                    post => (SelectiveCabeceraAuthority.CustomAt(system, index, post)?.Construction ?? system.HeaderConstruction)
                        == FrameConstruction.StructuralBolted,
                    catalog,
                    fondos > 1 ? "Fondo " + (fondo + 1) + ", frente " : "Frente ");
                if (reason != null)
                {
                    return reason;
                }
            }

            return null;
        }

        /// <summary>Stops the BOM of a rack with a larguero that does not connect.</summary>
        internal static void Require(SelectiveRackSystem system, RackCatalog catalog)
        {
            var reason = BlockReason(system, catalog);
            if (reason != null)
            {
                throw new RackOutputBlockedException(reason);
            }
        }

        /// <summary>
        /// The same check on the view of ONE fondo, as the frontal builder receives it (its bays and its row of
        /// cabeceras): the drawing of a front never puts a ménsula on a post it does not bolt to.
        /// </summary>
        internal static void RequireInView(SelectiveRackSystem view, RackCatalog catalog)
        {
            if (view == null)
            {
                return;
            }

            var reason = BlockReason(
                view.Bays,
                post => ((post < view.PostCabeceras.Count ? view.PostCabeceras[post] : null)?.Construction ?? view.HeaderConstruction)
                    == FrameConstruction.StructuralBolted,
                catalog,
                "Frente ");
            if (reason != null)
            {
                throw new RackOutputBlockedException(reason);
            }
        }

        private static string BlockReason(IList<SelectiveBay> bays, Func<int, bool> structuralPost, RackCatalog catalog, string where)
        {
            if (bays == null)
            {
                return null;
            }

            for (var bay = 0; bay < bays.Count; bay++)
            {
                if (bays[bay] == null || !(structuralPost(bay) || structuralPost(bay + 1)))
                {
                    continue;
                }

                foreach (var level in bays[bay].Levels)
                {
                    if (level == null || Connects(catalog, level.BeamId))
                    {
                        continue;
                    }

                    var label = string.IsNullOrWhiteSpace(level.BeamId) ? "(sin larguero)" : catalog?.DescribeId(level.BeamId) ?? level.BeamId;
                    return where + (bay + 1) + ": el larguero «" + label + "» no conecta con el poste estructural "
                        + "(su ménsula no es de troquel redondo). Elige un larguero de troquel redondo.";
                }
            }

            return null;
        }
    }
}
