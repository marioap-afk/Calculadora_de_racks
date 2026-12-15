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
    /// The larguero of a rack of structural bolted cabeceras (I-72 A-7; per rack since A-8, which leaves a rack with
    /// ONE cabecera type: every front of such a rack has its two ends on structural posts).
    /// <para>
    /// The rule is the one the Owner agreed for the systems (decisions §20 and the scope of A-6): in such a rack the
    /// DEFAULT larguero is the one of troquel redondo, the default applies to the levels that name none, and a
    /// larguero that was chosen is VALIDATED against the anchors of the front. It is never replaced: a chosen
    /// larguero whose ménsula is not the one of troquel redondo stops the output with its reason, in the drawing, in
    /// the BOM and at the output gate alike.
    /// </para>
    /// </summary>
    public static class SelectiveStructuralBeams
    {
        /// <summary>The larguero such a rack proposes: the one the Owner named in the scope of A-6.</summary>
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
            if (system == null || system.HeaderConstruction != FrameConstruction.StructuralBolted)
            {
                return null;
            }

            var fondos = SelectiveDepthLayout.Count(system);
            for (var fondo = 0; fondo < fondos; fondo++)
            {
                var reason = BlockReason(
                    SelectiveDepthLayout.BaysOfFondo(system, fondo),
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
        /// The same check on the view of ONE fondo, as the frontal builder receives it (its bays): the drawing of a
        /// front never puts a ménsula on a post it does not bolt to.
        /// </summary>
        internal static void RequireInView(SelectiveRackSystem view, RackCatalog catalog)
        {
            if (view == null || view.HeaderConstruction != FrameConstruction.StructuralBolted)
            {
                return;
            }

            var reason = BlockReason(view.Bays, catalog, "Frente ");
            if (reason != null)
            {
                throw new RackOutputBlockedException(reason);
            }
        }

        private static string BlockReason(IList<SelectiveBay> bays, RackCatalog catalog, string where)
        {
            if (bays == null)
            {
                return null;
            }

            for (var bay = 0; bay < bays.Count; bay++)
            {
                if (bays[bay] == null)
                {
                    continue;
                }

                foreach (var level in bays[bay].Levels)
                {
                    if (level == null)
                    {
                        continue;
                    }

                    // I-75: the back larguero hangs on the same structural post, so it must connect too.
                    foreach (var beamId in new[] { level.BeamId, level.BackBeamOrFront })
                    {
                        if (Connects(catalog, beamId))
                        {
                            continue;
                        }

                        var label = string.IsNullOrWhiteSpace(beamId) ? "(sin larguero)" : catalog?.DescribeId(beamId) ?? beamId;
                        return where + (bay + 1) + ": el larguero «" + label + "» no conecta con el poste estructural "
                            + "(su ménsula no es de troquel redondo). Elige un larguero de troquel redondo; si lo gobierna una variable de la "
                            + "lista «Larguero», cámbiala en «Variables» o desvincúlalo."; // I-74 Lote 07 (re-revisión, D)
                    }
                }
            }

            return null;
        }
    }
}
