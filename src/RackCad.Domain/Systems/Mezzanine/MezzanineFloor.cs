using System;
using System.Collections.Generic;

namespace RackCad.Domain.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 2: a side of a rectangular floor, seen in plan with X to the right and Y up: the front is the edge at Y = 0, the back the
    /// one at Y = width, the left the one at X = 0 and the right the one at X = length.
    /// </summary>
    public enum MezzanineSide
    {
        Front = 0,
        Right = 1,
        Back = 2,
        Left = 3,
    }

    /// <summary>I-78 Lote 2: what a floor is made of. Its panels are counted by piece and by area alike.</summary>
    public enum MezzanineDeckType
    {
        /// <summary>Open grating (rejilla): where there are no wheels; lets the sprinklers through.</summary>
        Grating = 0,

        /// <summary>Corrugated steel deck with a resin board on top: smooth, for carts.</summary>
        SteelDeckBoard = 1,

        /// <summary>A board alone (wood or resin) on the joists.</summary>
        Board = 2,
    }

    /// <summary>I-78 Lote 2: what holds the floor up.</summary>
    public enum MezzanineSupport
    {
        /// <summary>The racks under it: their floor largueros carry the panels (I-78 Lote 1: one side at the edges).</summary>
        OnRacks = 0,

        /// <summary>Its own structure: columns, main beams along X and secondary beams along Y.</summary>
        Structural = 1,
    }

    /// <summary>I-78 Lote 2: what goes in an opening of an edge.</summary>
    public enum MezzanineAccessType
    {
        /// <summary>A straight stair that climbs from the floor of the building to the edge, outside the floor.</summary>
        Stair = 0,

        /// <summary>A pallet gate of two barriers, inside the edge.</summary>
        PalletGate = 1,

        /// <summary>A fixed ladder with its cage, outside the edge.</summary>
        Ladder = 2,

        /// <summary>A gap with nothing (where the floor meets another floor, a lift or a wall).</summary>
        Opening = 3,
    }

    /// <summary>
    /// I-78 Lote 2: an access in an edge: its type, its side, where it starts along the side (from the left on the front and the back, from
    /// the front on the left and the right) and its width along the side, in inches.
    /// </summary>
    public sealed record MezzanineAccess(MezzanineAccessType Type, MezzanineSide Side, double Offset, double Width);

    /// <summary>
    /// I-78 Lote 2: a rectangular mezzanine floor as the page «Mezzanine» describes it, in inches: its size and the height of its walking
    /// surface; its panels; what holds it up (with the spans of its columns and the spacing of its secondary beams when it has its own
    /// structure); which sides carry barandal and how far apart its posts go; the steps of its stairs; and its accesses. Immutable; nothing of
    /// it is saved in this lot.
    /// </summary>
    public sealed record MezzanineFloor(
        string Name,
        double Length,
        double Width,
        double Elevation,
        MezzanineDeckType Deck,
        double PanelLength,
        double PanelWidth,
        MezzanineSupport Support,
        double ColumnSpanX,
        double ColumnSpanY,
        double JoistSpacing,
        bool GuardrailFront,
        bool GuardrailRight,
        bool GuardrailBack,
        bool GuardrailLeft,
        double PostSpacing,
        double StairMaxRiser,
        double StairTread,
        IReadOnlyList<MezzanineAccess> Accesses)
    {
        /// <summary>The accesses, never null.</summary>
        public IReadOnlyList<MezzanineAccess> AccessesOrEmpty => Accesses ?? Array.Empty<MezzanineAccess>();

        /// <summary>The length of a side: the front and the back run along X, the left and the right along Y.</summary>
        public double SideLength(MezzanineSide side) => side == MezzanineSide.Front || side == MezzanineSide.Back ? Length : Width;

        /// <summary>Whether that side carries barandal.</summary>
        public bool HasGuardrail(MezzanineSide side) => side switch
        {
            MezzanineSide.Front => GuardrailFront,
            MezzanineSide.Right => GuardrailRight,
            MezzanineSide.Back => GuardrailBack,
            _ => GuardrailLeft,
        };
    }
}
