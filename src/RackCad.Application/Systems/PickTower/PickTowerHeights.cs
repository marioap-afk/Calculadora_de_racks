using System;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0078): the height the headers of a tower need, by the rule of the Dinámico and the Push Back: the highest end of the
    /// beds of the last level, its beam and a third of the clear of a load, up to the next whole foot. The tower has one height, so it is the
    /// one its highest bed asks for; a level with no beds yet counts at its elevation.
    /// </summary>
    public static class PickTowerHeights
    {
        /// <summary>
        /// The tower with its height calculated, when it follows its levels; one written by hand stays. Every change of a tower goes through here,
        /// so nothing else has to know where the height comes from.
        /// </summary>
        public static PickTowerRack Settled(PickTowerRack rack)
        {
            if (rack == null) return null;
            var height = FixedBy(rack) is { } template ? template.Cabecera.Height : rack.IsHeightCalculated ? Calculated(rack) : rack.Height;
            return height.Equals(rack.Height) ? rack : rack with { Height = height };
        }

        /// <summary>The template that gives the tower its height: one of fixed height; null when the tower has its own.</summary>
        public static DrawingCabeceraTemplate FixedBy(PickTowerRack rack) =>
            PickTowerCabeceraTemplate.Of(rack) is { EachPostHeight: false } template ? template : null;

        /// <summary>Why the height of the tower does not change by itself; null when it does.</summary>
        internal static string TemplateText(PickTowerRack rack) =>
            FixedBy(rack) is { } template
                ? "la da la plantilla de cabecera «" + template.Name + "». Desvincula la altura, o elige «Calculadas» en «Plantilla de cabecera»."
                : null;

        /// <summary>The height written by hand, or null to go back to the calculated one.</summary>
        public static PickTowerRack With(PickTowerRack rack, double? height) =>
            Settled(height.HasValue ? rack with { Height = height.Value, IsHeightCalculated = false } : rack with { IsHeightCalculated = true });

        public static double Calculated(PickTowerRack rack)
        {
            var layout = PickTowerLayout.Of(rack);
            var finish = (Positive(rack.PalletHeight) + DynamicHeaderHeightCalculator.ClearAllowance) * DynamicHeaderHeightCalculator.TopFinishFraction;
            // With nothing over it, a header still has to hold its lattice, and to pass the load on the floor.
            var needed = Math.Max(PickTowerRules.MinHeaderHeight, Positive(rack.PalletHeight) + finish);
            needed = Math.Max(needed, TopLoadLevel(rack, layout) + DynamicRackDefaults.DefaultBeamDepth + finish);
            if (rack.HasTunnel) needed = Math.Max(needed, layout.Central.Base + PickTowerRules.MinHeaderHeight);
            if (rack.CrossTunnels?.Count > 0) needed = Math.Max(needed, layout.Across.Base + PickTowerRules.MinHeaderHeight);
            return DynamicHeaderHeightCalculator.RoundUpToCommercialFoot(Math.Round(Math.Min(needed, PickTowerRules.MaxLength), 6));
        }

        /// <summary>The highest a beam of the tower is: the high end of its highest bed, or the last level when it has none yet; 0 with only the floor.</summary>
        public static double TopLoadLevel(PickTowerRack rack) => TopLoadLevel(rack, PickTowerLayout.Of(rack));

        private static double TopLoadLevel(PickTowerRack rack, PickTowerLayout layout)
        {
            var top = 0.0;
            for (var level = 0; level < rack.LevelCount; level++)
            {
                if (level > 0) Count(layout.ElevationOf(level));
                if (!(rack.PalletDepth > 0)) continue; // a tower half written: its beds cannot be measured
                for (var front = 1; front <= (rack.Fronts?.Count ?? 0); front++)
                    foreach (var load in PickTowerStretch.At(rack, layout, front, level)) Count(load.Top);
            }

            return top;

            void Count(double end)
            {
                if (double.IsFinite(end)) top = Math.Max(top, end);
            }
        }

        private static double Positive(double value) => value > 0 && double.IsFinite(value) ? value : 0;
    }
}
