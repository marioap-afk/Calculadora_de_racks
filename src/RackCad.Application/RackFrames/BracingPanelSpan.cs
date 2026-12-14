using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// Where a bracing panel is, read from its two horizontals (I-76). A panel's own <see cref="BracingPanel.StartElevation"/> and
    /// <see cref="BracingPanel.EndElevation"/> are DERIVED: <see cref="BracingPanelMemberBuilder.RefreshPhysicalModel"/> writes them, the
    /// drawing does not store them and a structural cabecera never derives them. Whatever draws or counts a panel reads it here, and so
    /// does the refresh itself. The first horizontal of an id wins.
    /// </summary>
    public static class BracingPanelSpan
    {
        /// <summary>The horizontals of a cabecera by id, the first of each id (duplicate-tolerant).</summary>
        public static IReadOnlyDictionary<string, FrameHorizontal> HorizontalsById(RackFrameConfiguration configuration)
            => (configuration?.Horizontals ?? new List<FrameHorizontal>())
                .GroupBy(horizontal => horizontal.Id ?? string.Empty)
                .ToDictionary(group => group.Key, group => group.First());

        /// <summary>The lower and the upper horizontal of a panel, by elevation; false when one of them is not in the cabecera.</summary>
        public static bool TryGet(BracingPanel panel, IReadOnlyDictionary<string, FrameHorizontal> horizontalsById, out FrameHorizontal bottom, out FrameHorizontal top)
        {
            bottom = null;
            top = null;
            if (panel == null || horizontalsById == null
                || !horizontalsById.TryGetValue(panel.LowerHorizontalId ?? string.Empty, out var lower)
                || !horizontalsById.TryGetValue(panel.UpperHorizontalId ?? string.Empty, out var upper))
            {
                return false;
            }

            bottom = lower.Elevation <= upper.Elevation ? lower : upper;
            top = ReferenceEquals(bottom, lower) ? upper : lower;
            return true;
        }

        /// <summary>
        /// The «Celosía en K» of a panel as the lateral draws it (<see cref="BracingDiagonalGeometry.KBracing"/>): the lower diagonal leaves
        /// above the topmost travesaño of a double bottom horizontal, and the setbacks, the spacing and the troquel are the cabecera's.
        /// </summary>
        public static KBracingElevations KBracing(RackFrameConfiguration configuration, FrameHorizontal bottom, FrameHorizontal top)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            if (bottom == null) throw new ArgumentNullException(nameof(bottom));
            if (top == null) throw new ArgumentNullException(nameof(top));
            var paso = configuration.PasoTroquel > 0.0 ? configuration.PasoTroquel : 2.0;
            var start = bottom.Elevation + (Math.Max(1, bottom.Quantity) - 1) * configuration.HorizontalDoubleOffsetTroqueles * paso;
            return BracingDiagonalGeometry.KBracing(start, top.Elevation,
                configuration.DiagonalStartOffsetTroqueles * paso, configuration.DiagonalEndOffsetTroqueles * paso,
                configuration.DiagonalDoubleSpacingTroqueles * paso, paso);
        }

        /// <summary>Whether a panel's «Celosía en K» has room for its two diagonals; a panel the rule cannot place counts as fitting.</summary>
        public static bool KBracingFits(RackFrameConfiguration configuration, BracingPanel panel)
            => !TryGet(panel, HorizontalsById(configuration), out var bottom, out var top) || KBracing(configuration, bottom, top).Fits;
    }
}
