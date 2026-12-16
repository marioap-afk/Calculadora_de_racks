using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>
    /// What the catalog admits in the bed of a front of a Dinámico, in one place for its editor, its variables, its drawing and its BOM
    /// (I-74 Lote 16): the rollers, and the smallest pitch of each one.
    /// </summary>
    public static class DynamicBedRules
    {
        /// <summary>The rollers of the catalog, by their diameter.</summary>
        public static IReadOnlyList<FlowBedComponentCatalogEntry> Rollers(RackCatalog catalog)
            => (catalog?.FlowBedProfiles ?? Enumerable.Empty<FlowBedComponentCatalogEntry>())
                .Where(entry => entry != null && entry.Diameter > 0.0 && string.Equals(entry.Role, "RODILLO", StringComparison.OrdinalIgnoreCase))
                .OrderBy(entry => entry.Diameter)
                .ToList();

        /// <summary>The roller of a front, by its id: the one it has, or the default one.</summary>
        public static string RollerOf(string rollerId) => string.IsNullOrWhiteSpace(rollerId) ? FlowBedDefaults.RollerId : rollerId.Trim();

        /// <summary>What a front keeps for a roller: nothing for the default one, so a bed as before stays as it was in the drawing and in the BOM.</summary>
        public static string OwnRoller(string rollerId)
            => string.IsNullOrWhiteSpace(rollerId) || string.Equals(rollerId.Trim(), FlowBedDefaults.RollerId, StringComparison.OrdinalIgnoreCase) ? null : rollerId.Trim();

        /// <summary>The smallest pitch a roller allows: its diameter rounded up to the inch, as the recipe of the bed does by default.</summary>
        public static double MinimumPitch(string rollerId, RackCatalog catalog)
        {
            var id = RollerOf(rollerId);
            var diameter = Rollers(catalog).FirstOrDefault(entry => string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase))?.Diameter ?? 0.0;
            return Math.Max(1.0, Math.Ceiling(diameter));
        }

        /// <summary>
        /// The pitch of a front that is not the one of its roller; null for the one of its roller, also when a variable gives that same number: the
        /// bed is the same, and so are its drawing and its line of the BOM.
        /// </summary>
        public static double? OwnPitch(DynamicRackFront front, RackCatalog catalog)
            => front?.RollerPitch is double pitch && pitch > 0.0 && Math.Abs(pitch - MinimumPitch(front.RollerId, catalog)) >= 1e-9 ? pitch : (double?)null;
    }
}
