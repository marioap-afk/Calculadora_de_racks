using System;
using System.Collections.Generic;

namespace RackCad.Domain.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): the type of the lane of one side of one level of a picking tower. <see cref="None"/> is a side with no lane. The three
    /// others carry pallet positions, which is what a tower is quoted by: a Dinámico (pallet flow) lane, loaded at its outer face and picked at
    /// the far end; a Push Back (reverse flow) lane, loaded and unloaded at its outer face; and a picking cell (a Push Back bed with no slope,
    /// loaded at the outer face and picked at the tunnel). Carton flow comes with Lote 3. Appended values only: the order is the one of the page.
    /// </summary>
    public enum PickTowerLaneType
    {
        None,
        Dynamic,
        PushBack,
        PickCell,
    }

    /// <summary>
    /// I-79 (Lote 1): the lane of one side of one level: its type and how many pallet positions deep it is. The left lane is loaded at the
    /// left outer face and runs to the right; the right lane is loaded at the right outer face and runs to the left.
    /// </summary>
    public sealed record PickTowerLane(PickTowerLaneType Type, int Positions)
    {
        /// <summary>A side with no lane.</summary>
        public static PickTowerLane Empty { get; } = new PickTowerLane(PickTowerLaneType.None, 0);

        public bool IsEmpty => Type == PickTowerLaneType.None;
    }

    /// <summary>
    /// I-79 (Lote 1): one level of the cross-section of the tower. <see cref="Elevation"/> is the height of the pallet support above the floor
    /// (inches); <see cref="PositionDepth"/> is the length one pallet position takes along the lane (inches), so a lane is
    /// <c>Positions × PositionDepth</c> long. Each level has one lane per side and the same configuration in every front (decision D-04).
    /// </summary>
    public sealed record PickTowerLevel(double Elevation, double PositionDepth, PickTowerLane Left, PickTowerLane Right);

    /// <summary>
    /// I-79 (Lote 1): the cross-section of a picking tower, as the lateral view of the drawings shows it: a block of lanes on each side and a
    /// picking tunnel in the middle, with a beam over the tunnel. Every length is in inches, as the rest of RackCad. <see cref="Fronts"/> is how
    /// many fronts (lanes side by side) the tower has along its length; the positions of a level are counted once per front.
    ///
    /// A plain value: nothing of it is persisted. The tower becomes a saved rack in a later lot, with its own ADR (decision D-10).
    ///
    /// Lote 2: <see cref="FrontWidth"/> is the width of one front along the tower, the same in every front (decision D-12), so the tower is
    /// <see cref="Length"/> = fronts × front width long; the front views and the plans of the levels are drawn with it.
    /// </summary>
    public sealed record PickTowerSection(
        string Name,
        int Fronts,
        double LoadHeight,
        double LeftBlockDepth,
        double TunnelWidth,
        double TunnelClearHeight,
        double TunnelBeamDepth,
        double RightBlockDepth,
        IReadOnlyList<PickTowerLevel> Levels)
    {
        /// <summary>The width of a front when nothing says otherwise (inches), the one of the drawings reviewed (decision D-12).</summary>
        public const double DefaultFrontWidth = 45;

        /// <summary>The width of one front along the tower (inches); the same in every front (decision D-04).</summary>
        public double FrontWidth { get; init; } = DefaultFrontWidth;

        /// <summary>The length of the tower along its fronts: fronts × front width.</summary>
        public double Length => Fronts * FrontWidth;

        /// <summary>The depth of a pick header when nothing says otherwise (inches), the one of the drawings reviewed (Lote 3, decision D-20).</summary>
        public const double DefaultHeaderDepth = 50;

        /// <summary>The depth of a header over the beam of the tunnel when nothing says otherwise (inches), as in the drawings reviewed.</summary>
        public const double DefaultBeamHeaderDepth = 42;

        /// <summary>Lote 3: the depth of the pick headers of the blocks (inches), outer post to outer post.</summary>
        public double HeaderDepth { get; init; } = DefaultHeaderDepth;

        /// <summary>Lote 3: the depth of the headers that stand on the beam of the tunnel (inches).</summary>
        public double BeamHeaderDepth { get; init; } = DefaultBeamHeaderDepth;

        /// <summary>The depth of the whole tower, outer face to outer face.</summary>
        public double TotalDepth => LeftBlockDepth + TunnelWidth + RightBlockDepth;

        /// <summary>The top of the beam over the tunnel: a lane may cross the tunnel only at this height or above.</summary>
        public double TunnelTop => TunnelClearHeight + TunnelBeamDepth;

        /// <summary>The levels, never null.</summary>
        public IReadOnlyList<PickTowerLevel> LevelsOrEmpty => Levels ?? Array.Empty<PickTowerLevel>();
    }
}
