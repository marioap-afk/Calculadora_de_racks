using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 16, ADR-0088): what the steel of the tunnels decides of the tower before anything else is computed. Everything over the tunnels starts at the same height: their free
    /// height and the deepest of what must respect it, the beams of the central tunnel, the frames of the tunnels across and, unless they may be lower, their transfer frames. That is the
    /// height of the tunnel beams of the tower, which it always had, so its headers and its levels are computed as before. With the frames measured inside, the width of the central tunnel
    /// is what is left between their columns and their columns; and the beams that arrive at the web of a transfer frame go lower by what its flange asks. With the steel off, or no
    /// catalog of sections, the tower stays as it is: its plan says why it is not drawn.
    /// </summary>
    public static class PickTowerSteelSizes
    {
        /// <summary>What is left between two flanges, or between a flange and what goes beside it (inches).</summary>
        public const double Gap = 0.5;

        /// <summary>The tower with what its steel decides; the same one when it has none, or the catalog does not load.</summary>
        public static PickTowerRack Settled(PickTowerRack rack)
        {
            if (rack?.Steel is not { IsOn: true }) return rack;
            var load = StructuralSectionCatalogSource.TryLoad();
            return load.Loaded ? Settled(rack, load.Catalog) : rack;
        }

        public static PickTowerRack Settled(PickTowerRack rack, StructuralSectionCatalog sections)
        {
            if (rack?.Steel is not { IsOn: true } steel || sections == null) return rack;
            var settled = rack;

            // The width of the central tunnel, from the columns of its frames.
            if (rack.HasTunnel && steel.Support == PickTowerTunnelSupport.Frames && steel.Measure == PickTowerTunnelMeasure.InsideFrames && steel.InsideWidth > 0
                && Draft(steel.Frame, sections) is { } central)
                settled = settled with { TunnelWidth = Math.Round(steel.InsideWidth + 2 * central.Left.Half + 2 * central.Right.Half, 4) };

            // How deep what goes under the free height is, with what its joints have under it.
            var depths = new List<double>();
            if (rack.HasTunnel) depths.Add(steel.Support == PickTowerTunnelSupport.Frames ? DepthOf(Draft(steel.Frame, sections)) : DepthOf(steel.Beam, sections));
            for (var i = 0; i < (rack.CrossTunnels?.Count ?? 0); i++)
            {
                if (!HasFrames(rack, i)) continue; // of one front: no frame, nothing under the free height
                var cross = steel.CrossAt(i);
                depths.Add(DepthOf(Draft(cross.Frame, sections)));
                if (rack.HasTunnel && steel.UnderTransfer == PickTowerTransferClear.Keep) depths.Add(DepthOf(Draft(cross.Transfer, sections)));
            }

            var known = depths.Where(depth => depth is > 0).ToList();
            if (known.Count > 0)
            {
                var deepest = Math.Round(known.Max(), 4);
                settled = settled with { TunnelBeam = deepest, CrossTunnelBeam = deepest };
            }

            // What the beams of the central tunnel go down at the web of each transfer frame.
            if (rack.HasTunnel && steel.Cross?.Count > 0)
            {
                var cross = steel.Cross.Select(one => one ?? new PickTowerCrossSteel()).Select(one => one with { Drop = DropOf(one, sections) }).ToList();
                if (!cross.SequenceEqual(steel.Cross)) settled = settled with { Steel = steel with { Cross = cross } };
            }

            return settled;
        }

        /// <summary>Whether a tunnel across has frames: one of one front has no line over it (<see cref="PickTowerSteelPlan.HasFrames"/>).</summary>
        public static bool HasFrames(PickTowerRack rack, int index) => PickTowerSteelPlan.HasFrames(rack, index);

        /// <summary>
        /// The free width between the columns of the frames of the central tunnel that keeps the tunnel as wide as it is: «Libre entre las columnas» starts with it, so changing how
        /// the width is measured does not move the tower. The one the steel has when its frame cannot be drafted.
        /// </summary>
        public static double InsideWidthOf(PickTowerRack rack)
        {
            var load = StructuralSectionCatalogSource.TryLoad();
            return InsideWidthOf(rack, load.Loaded ? load.Catalog : null);
        }

        public static double InsideWidthOf(PickTowerRack rack, StructuralSectionCatalog sections)
        {
            var steel = rack?.Steel ?? PickTowerSteel.Off;
            if (sections == null || Draft(steel.Frame, sections) is not { } frame) return steel.InsideWidth;
            var inside = rack.TunnelWidth - 2 * frame.Left.Half - 2 * frame.Right.Half;
            return inside > 0 ? Math.Round(inside, 4) : steel.InsideWidth;
        }

        /// <summary>How much lower than the others a beam of the central tunnel goes when it arrives at the web of that transfer frame: under its top flange and a little more.</summary>
        public static double DropOf(PickTowerCrossSteel cross, StructuralSectionCatalog sections) =>
            cross?.Joint != PickTowerTransferJoint.Web || cross.Transfer?.Content?.Beam is not { } beam || SteelBeamSection.Of(beam, sections) is not { } section
                ? 0 : Quarter(section.FlangeThickness + Gap);

        /// <summary>Up to the next quarter of an inch.</summary>
        public static double Quarter(double value) => Math.Ceiling(value * 4 - 1e-9) / 4;

        /// <summary>A frame of that choice, of any span and height: what goes under its beam does not depend on them. Null when it cannot be placed.</summary>
        internal static SteelFrameParts Draft(PickTowerFrameChoice choice, StructuralSectionCatalog sections) => choice?.Content == null ? null
            : SteelFrameParts.Of(new SteelFrame { Span = 240, SpanMode = SteelFrameSpanMode.Faces, Height = 200, HeightMode = SteelFrameHeightMode.TopOfBeam, Content = choice.Content }, sections);

        // From the top of the beam to what is lowest under it.
        private static double DepthOf(SteelFrameParts parts) => parts == null ? 0 : parts.Top - parts.Clear;

        private static double DepthOf(PickTowerBeamChoice choice, StructuralSectionCatalog sections)
        {
            if (choice?.Content == null || SteelBeamParts.Of(new SteelBeam { Length = 240, Content = choice.Content }, sections) is not { } parts) return 0;
            var under = parts.Plates.Select(plate => -plate.Box.MinY).DefaultIfEmpty(0).Max();
            return Math.Max(parts.Section.Height, under);
        }
    }
}
