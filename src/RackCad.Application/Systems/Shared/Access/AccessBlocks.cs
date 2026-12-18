using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2 (ADR-0072): the blocks of the accesses, with the names the catalogue gives a piece in a view (<c>pieza_VISTA</c>) and a
    /// provisional geometry that stands in for each until the Owner draws it (listed in
    /// <c>docs/automation/evidence/I-78-bloques-provisionales.md</c>). Every block is drawn in its own frame: its X runs along the edge it
    /// sits on and its +Y points INTO the floor, so a placement only turns it to the edge.
    /// </summary>
    public static class AccessBlocks
    {
        /// <summary>A post of barandal in plan: 2" x 2", centered on its point.</summary>
        public const string GuardrailPost = "BARANDAL_POSTE_PLANTA";

        /// <summary>A pallet gate of two barriers in plan, for an opening of <see cref="PalletGateNominal"/>; placements scale it along X.</summary>
        public const string PalletGate = "PUERTA_TARIMA_PLANTA";

        /// <summary>A fixed ladder with its cage in plan, outside the edge, <see cref="LadderNominal"/> wide; placements scale it along X.</summary>
        public const string Ladder = "ESCALA_MARINA_PLANTA";

        /// <summary>The nominal opening of <see cref="PalletGate"/> and the depth between its two barriers.</summary>
        public const double PalletGateNominal = 60.0;

        public const double PalletGateDepth = 56.0;

        /// <summary>The nominal width of <see cref="Ladder"/>.</summary>
        public const double LadderNominal = 18.0;

        /// <summary>The side of the provisional post.</summary>
        public const double PostSide = 2.0;

        /// <summary>The definition of each shared block, with its provisional geometry.</summary>
        public static IReadOnlyList<AccessBlockDefinition> All { get; } = new[]
        {
            new AccessBlockDefinition(GuardrailPost, "Poste de barandal (planta), 2\" x 2\" al centro del punto.",
                new[] { AccessCurve.Box(AccessSketchRole.Guardrail, -PostSide / 2, -PostSide / 2, PostSide / 2, PostSide / 2) }),
            new AccessBlockDefinition(PalletGate,
                "Puerta de tarima de doble barrera (planta), para un claro de 60\" a lo largo de la orilla; barrera de afuera en la orilla y la de adentro a 56\".",
                new[]
                {
                    AccessCurve.Box(AccessSketchRole.Access, 0, 0, PalletGateNominal, 2),
                    AccessCurve.Box(AccessSketchRole.Access, 0, PalletGateDepth - 2, PalletGateNominal, PalletGateDepth),
                    AccessCurve.Line(AccessSketchRole.Access, new AccessPoint(0, 2), new AccessPoint(0, PalletGateDepth - 2)),
                    AccessCurve.Line(AccessSketchRole.Access, new AccessPoint(PalletGateNominal, 2), new AccessPoint(PalletGateNominal, PalletGateDepth - 2)),
                }),
            new AccessBlockDefinition(Ladder,
                "Escala marina con jaula (planta), 18\" de ancho, por fuera de la orilla: largueros, peldaño y la jaula en semicírculo.",
                LadderCurves()),
        };

        /// <summary>The definition of a shared block by its name; null when it is not one of them.</summary>
        public static AccessBlockDefinition Of(string name) => All.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

        // The rails 7" off the edge (the clearance behind the rungs), the rung between them and a cage of 28" across, outside the edge.
        private static IReadOnlyList<AccessCurve> LadderCurves()
        {
            const double rails = -8.0;
            var curves = new List<AccessCurve>
            {
                AccessCurve.Box(AccessSketchRole.Access, 0, rails - 1, 2, rails + 1),
                AccessCurve.Box(AccessSketchRole.Access, LadderNominal - 2, rails - 1, LadderNominal, rails + 1),
                AccessCurve.Line(AccessSketchRole.Access, new AccessPoint(2, rails), new AccessPoint(LadderNominal - 2, rails)),
            };

            const double radius = 14.0;
            var center = new AccessPoint(LadderNominal / 2, rails);
            var cage = new List<AccessPoint>();
            for (var i = 0; i <= 12; i++)
            {
                var angle = Math.PI + Math.PI * i / 12; // from the left, around the outside, to the right
                cage.Add(new AccessPoint(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle)));
            }

            curves.Add(new AccessCurve(AccessSketchRole.Access, cage, false));
            return curves;
        }
    }
}
