using System;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// The guard every builder of the FORMED cabecera opens with (ADR-0053). Those builders — the lateral and planta
    /// layouts and the BOM — are shared by Selectivo, Dinámico and Push Back, which call them without knowing the
    /// construction. They therefore do NOT dispatch: handed a structural bolted cabecera they fail with their reason,
    /// so a structural cabecera can never be drawn or counted as a formed one, whatever route brought it there.
    /// The loose-cabecera entries choose the structural rule BEFORE reaching them.
    /// </summary>
    public static class FormedCabecera
    {
        public const string StructuralRejection =
            "Esta operación es de la cabecera formada y recibió una cabecera estructural atornillada.";

        /// <summary>Throws when <paramref name="configuration"/> is structural bolted; a null one is left to the caller.</summary>
        public static void Require(RackFrameConfiguration configuration)
        {
            if (configuration != null && configuration.Construction == FrameConstruction.StructuralBolted)
            {
                throw new InvalidOperationException(StructuralRejection);
            }
        }
    }
}
