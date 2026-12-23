using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Domain.Systems.PickTower
{
    /// <summary>I-79 (Lote 7, ADR-0076): the two load faces of a picking tower. A is the left one of the lateral, B the right one.</summary>
    public enum PickTowerSide
    {
        A = 0,
        B = 1,
    }

    /// <summary>What a front of the tower is: it carries pallets, it is an aisle (its posts stay, no beds) or there is no rack in it.</summary>
    public enum PickTowerFrontUse
    {
        Loaded = 0,
        Aisle = 1,
        Blank = 2,
    }

    /// <summary>What a side of a cell carries.</summary>
    public enum PickTowerBedKind
    {
        /// <summary>Nothing.</summary>
        None = 0,

        /// <summary>A Push Back bed: it is loaded and unloaded at the face of its side.</summary>
        PushBack = 1,

        /// <summary>A Dinámico bed: it is loaded at the face of its side and unloaded at its inner end (the picking tunnel).</summary>
        Dynamic = 2,

        /// <summary>Pallets on the floor, with no bed. Only on the floor level.</summary>
        Floor = 3,
    }

    /// <summary>One side of a cell: what it carries and how many pallets deep.</summary>
    public sealed record PickTowerBed(PickTowerBedKind Kind, int Pallets)
    {
        public static PickTowerBed Empty { get; } = new PickTowerBed(PickTowerBedKind.None, 0);

        public bool IsEmpty => Kind == PickTowerBedKind.None;
    }

    /// <summary>A Dinámico bed that crosses the tower from face to face. <see cref="LoadedAtB"/> false: from A to B; true: from B to A.</summary>
    public sealed record PickTowerThroughBed(int Pallets, bool LoadedAtB);

    /// <summary>One front on one level: a bed per side, or one that crosses the tower (and then the sides are empty).</summary>
    public sealed record PickTowerCell(PickTowerBed A, PickTowerBed B, PickTowerThroughBed Through)
    {
        public static PickTowerCell Empty { get; } = new PickTowerCell(PickTowerBed.Empty, PickTowerBed.Empty, null);

        public static PickTowerCell Crossing(int pallets, bool loadedAtB) =>
            new PickTowerCell(PickTowerBed.Empty, PickTowerBed.Empty, new PickTowerThroughBed(pallets, loadedAtB));

        /// <summary>The bed of a side, never null.</summary>
        public PickTowerBed On(PickTowerSide side) => (side == PickTowerSide.A ? A : B) ?? PickTowerBed.Empty;

        public PickTowerCell With(PickTowerSide side, PickTowerBed bed) => side == PickTowerSide.A
            ? this with { A = bed ?? PickTowerBed.Empty, Through = null }
            : this with { B = bed ?? PickTowerBed.Empty, Through = null };

        public bool IsEmpty => Through == null && On(PickTowerSide.A).IsEmpty && On(PickTowerSide.B).IsEmpty;
    }

    /// <summary>One front: what it is, its own width (null: the one of the tower) and its cells, the floor first and then the levels upwards.</summary>
    public sealed record PickTowerFront(PickTowerFrontUse Use, double? Width, IReadOnlyList<PickTowerCell> Cells)
    {
        /// <summary>The cell of a level (0 = the floor), never null.</summary>
        public PickTowerCell At(int level) => Cells != null && level >= 0 && level < Cells.Count ? Cells[level] ?? PickTowerCell.Empty : PickTowerCell.Empty;

        // A record compares a list by reference; two fronts with the same cells are the same front (the distinct cuts depend on it).
        public bool Equals(PickTowerFront other) =>
            other != null && Use == other.Use && Width == other.Width && PickTowerLists.Same(Cells, other.Cells);

        public override int GetHashCode() => HashCode.Combine(Use, Width, Cells?.Count ?? 0);
    }

    /// <summary>A tunnel across the tower: on one side, the fronts <see cref="From"/> to <see cref="To"/> (1-based) leave the floor free.</summary>
    public sealed record PickTowerCrossTunnel(PickTowerSide Side, int From, int To)
    {
        public bool Covers(int front) => front >= From && front <= To;
    }

    /// <summary>«Avanzado»: the depth written by hand for one header or separator, by its position from side A (0-based).</summary>
    public sealed record PickTowerModuleDepth(int Index, double Depth);

    /// <summary>Where the headers of a line of posts are counted from: the face of side A, the face of side B or, over the central tunnel, its side A.</summary>
    public enum PickTowerHeaderZone
    {
        A = 0,
        B = 1,
        Tunnel = 2,
    }

    /// <summary>
    /// One header of one line of posts: the line (0 is before front 1), where it is counted from and its number there (1-based). It is the same header
    /// when the tower gets others: nothing is inserted before it.
    /// </summary>
    public readonly record struct PickTowerHeaderKey(int Line, PickTowerHeaderZone Zone, int Number);

    /// <summary>
    /// Lote 11, «Avanzado»: how high one header of one line goes, from the floor, when it is not the height of the tower. One whose line or whose header
    /// the tower does not have now says nothing, and speaks again when it is back.
    /// </summary>
    public sealed record PickTowerHeaderHeight(PickTowerHeaderKey Header, double Height);

    /// <summary>What covers the floor of an aisle, over its joists.</summary>
    public enum PickTowerDeck
    {
        /// <summary>Nothing: only the beams and the joists.</summary>
        None = 0,

        /// <summary>Chipboard of 38 mm.</summary>
        Chipboard = 1,

        /// <summary>Anti-slip sheet steel.</summary>
        Sheet = 2,

        Grating = 3,

        Mdf = 4,

        Resindek = 5,

        /// <summary>Losacero: the steel deck with its concrete.</summary>
        SteelDeck = 6,
    }

    /// <summary>A level (1-based: the floor of the building needs none) of an aisle front.</summary>
    public readonly record struct PickTowerFloorCell(int Front, int Level);

    /// <summary>
    /// Lote 11: the floors someone walks on in the aisles of the tower, one per level: largueros at every post of its two lines, the joists and the
    /// cover between them and a railing at each end. Off in a tower from before. The levels and the fronts it does not name have one.
    /// </summary>
    public sealed record PickTowerFloors
    {
        /// <summary>A tower with no floors in its aisles, with what they would be.</summary>
        public static PickTowerFloors Off { get; } = new PickTowerFloors();

        public bool IsOn { get; init; }

        /// <summary>Where the largueros of each level are hung, the first level first; null, or no number for a level: the elevation of its beds.</summary>
        public IReadOnlyList<double?> Elevations { get; init; } = Array.Empty<double?>();

        /// <summary>The levels of the aisles that have no floor.</summary>
        public IReadOnlyList<PickTowerFloorCell> Without { get; init; } = Array.Empty<PickTowerFloorCell>();

        public double BeamPeralte { get; init; } = 4;

        /// <summary>The larguero at the ends of a floor; null: the escalón that goes with the troquel of the post.</summary>
        public string EdgeBeamId { get; init; }

        /// <summary>The one with floor at both sides; null: the escalón with an angle that goes with the troquel of the post.</summary>
        public string InnerBeamId { get; init; }

        /// <summary>The entrepaños across each front, from larguero to larguero (I-79 Lote 12: they took the place of the joists, with their name in the
        /// file); 0: none.</summary>
        public int Joists { get; init; } = 3;

        public PickTowerDeck Deck { get; init; } = PickTowerDeck.Grating;

        /// <summary>Rails of the railing at each end of a floor; 0: none.</summary>
        public int Rails { get; init; } = 3;

        /// <summary>From what is walked on to the top of the railing.</summary>
        public double RailHeight { get; init; } = 48;

        /// <summary>The elevation written for a level (1-based); null when it has the one of its beds.</summary>
        public double? ElevationAt(int level) => Elevations != null && level >= 1 && level <= Elevations.Count ? Elevations[level - 1] : null;

        public bool Equals(PickTowerFloors other) => other != null && IsOn == other.IsOn && BeamPeralte == other.BeamPeralte && EdgeBeamId == other.EdgeBeamId
            && InnerBeamId == other.InnerBeamId && Joists == other.Joists && Deck == other.Deck && Rails == other.Rails && RailHeight == other.RailHeight
            && PickTowerLists.Same(Elevations, other.Elevations) && PickTowerLists.Same(Without, other.Without);

        public override int GetHashCode() => HashCode.Combine(IsOn, BeamPeralte, EdgeBeamId, InnerBeamId, Joists, Deck, Rails, RailHeight);
    }

    /// <summary>
    /// I-79 (Lote 7, ADR-0076): a picking tower described front by front, in inches. Its structure is a row of headers and separators from
    /// side A to side B, the same in every front; the headers over the central tunnel, and those of a side over a tunnel across, stand on the
    /// tunnel beam. Everything here is what the user writes; what follows from it (each module, each bed length) is computed in Application.
    /// </summary>
    public sealed record PickTowerRack
    {
        public const double DefaultFrontWidth = 48;

        /// <summary>The links of a tower that has none; it cannot be written.</summary>
        public static readonly IDictionary<string, string> NoLinks = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>());

        public string Name { get; init; } = string.Empty;

        /// <summary>The type of header of the whole tower: formed or structural. A rack has one (I-72).</summary>
        public FrameConstruction Construction { get; init; } = FrameConstruction.StructuralBolted;

        /// <summary>Lote 11: the post of the catalog every header has; null for the one of its type. A cabecera template with its own post gives it.</summary>
        public string PostId { get; init; }

        /// <summary>The height of the headers that stand on the floor.</summary>
        public double Height { get; init; }

        /// <summary>
        /// The height is the one the levels ask for, and follows them (<c>PickTowerHeights</c>); false: it was written by hand, or the tower comes
        /// from before it was calculated.
        /// </summary>
        public bool IsHeightCalculated { get; init; }

        /// <summary>
        /// The cabecera template of the drawing every header of the tower takes (I-76), each with its own depth; null for the calculated ones. It
        /// is a copy of the tower and nobody changes it in place.
        /// </summary>
        public DrawingCabeceraTemplate CabeceraTemplate { get; init; }

        /// <summary>How many headers stand on the floor on each side.</summary>
        public int HeadersA { get; init; }

        public int HeadersB { get; init; }

        public double HeaderDepth { get; init; }

        public double SeparatorDepth { get; init; }

        public bool HasTunnel { get; init; }

        /// <summary>
        /// The width the modules over the central tunnel are calculated from. The real one, between the headers of side A and those of side B,
        /// is the sum of those modules: the same, unless «Avanzado» changed one (<c>PickTowerLayout.TunnelWidth</c>).
        /// </summary>
        public double TunnelWidth { get; init; }

        /// <summary>The free height of the tunnels, the central one and those across.</summary>
        public double TunnelClear { get; init; }

        /// <summary>The height of the beam of the central tunnel: its place is kept, and with <see cref="Steel"/> on, it is the one of its beams.</summary>
        public double TunnelBeam { get; init; }

        /// <summary>The height of the beam of the tunnels across, as that of <see cref="TunnelBeam"/>.</summary>
        public double CrossTunnelBeam { get; init; }

        /// <summary>The depth of the headers over the central tunnel.</summary>
        public double UpperHeaderDepth { get; init; }

        /// <summary>«Avanzado»: the depths written by hand. A module that is not here has the calculated one.</summary>
        public IReadOnlyList<PickTowerModuleDepth> ModuleDepths { get; init; } = Array.Empty<PickTowerModuleDepth>();

        /// <summary>Lote 11, «Avanzado»: the headers with a height of their own, line by line. A header that is not here has <see cref="Height"/>.</summary>
        public IReadOnlyList<PickTowerHeaderHeight> HeaderHeights { get; init; } = Array.Empty<PickTowerHeaderHeight>();

        public double PalletFront { get; init; }

        /// <summary>The depth one pallet takes along a bed.</summary>
        public double PalletDepth { get; init; }

        public double PalletHeight { get; init; }

        /// <summary>The length of the beams of a front; a front may have its own.</summary>
        public double FrontWidth { get; init; } = DefaultFrontWidth;

        /// <summary>
        /// Lote 15: the length of the beams is the one the front of a pallet asks for, and follows it (<c>PickTowerWidths</c>), as in the Dinámico and
        /// the Push Back; false: it was written by hand, or the tower comes from before it was calculated.
        /// </summary>
        public bool IsFrontWidthCalculated { get; init; }

        /// <summary>
        /// Lote 15: the derived posts, the ones where two separators meet with no header between them, go with a second post beside them, as in the
        /// Dinámico and the Push Back. Always, unless somebody asks otherwise; a tower saved before has them alone, as it was drawn.
        /// </summary>
        public bool DerivedPostReinforced { get; init; } = true;

        /// <summary>
        /// Lote 15: how many dimensions the views draw, the levels of the other systems. <see cref="DimensionDetail.Standard"/> are the ones a tower
        /// always drew, so a tower saved before draws them as it did; <see cref="DimensionDetail.None"/> draws none.
        /// </summary>
        public DimensionDetail Dimensions { get; init; } = DimensionDetail.Standard;

        /// <summary>
        /// Lote 15: the kinds of view that draw them, as «Mostrar cotas en» of the other systems: the front views of the sides (Frontal), the cuts
        /// (Lateral) and the plans of the levels (Planta). Null is all of them, as a tower always drew them.
        /// </summary>
        public DimensionViewVisibility? DimensionViews { get; init; }

        /// <summary>The elevation of the lower end of the beds of each level over the floor, from the bottom up. The floor is not in the list.</summary>
        public IReadOnlyList<double> Levels { get; init; } = Array.Empty<double>();

        public IReadOnlyList<PickTowerFront> Fronts { get; init; } = Array.Empty<PickTowerFront>();

        public IReadOnlyList<PickTowerCrossTunnel> CrossTunnels { get; init; } = Array.Empty<PickTowerCrossTunnel>();

        /// <summary>Lote 11: the floors of the aisles; never null.</summary>
        public PickTowerFloors Floors { get; init; } = PickTowerFloors.Off;

        /// <summary>
        /// Lote 16 (ADR-0088): the steel of the tunnels, of the rigid frames and the beams of the drawing; never null. While it is on, <see cref="TunnelBeam"/>
        /// and <see cref="CrossTunnelBeam"/> are the room its beams take, and the tower computes them.
        /// </summary>
        public PickTowerSteel Steel { get; init; } = PickTowerSteel.Off;

        /// <summary>
        /// Lote 9: the safety elements, one selection per family, as those of a Dinámico: its exit is side A and its entrance is side B, and its
        /// posts are the lines of posts of the tower. They belong to the tower: whoever changes one puts another list in its place.
        /// </summary>
        public IReadOnlyList<SelectiveSafetySelection> Safety { get; init; } = Array.Empty<SelectiveSafetySelection>();

        /// <summary>Whether the views draw the pallets (a visual reference; never in the BOM).</summary>
        public bool DrawPallets { get; init; } = true;

        /// <summary>
        /// The fields governed by a project variable, by the token of their property, as <c>DynamicRackDesign.ValueLinks</c> of a Dinámico. The
        /// copies of a tower share it: whoever changes the links puts another one in its place and never writes in this one.
        /// </summary>
        public IDictionary<string, string> ValueLinks { get; init; } = NoLinks;

        /// <summary>The top of the beam of the central tunnel, from the floor, with its free height whole.</summary>
        public double TunnelTop => TunnelClear + TunnelBeam;

        /// <summary>The top of the beam of the tunnels across, from the floor, with their free height whole.</summary>
        public double CrossTunnelTop => TunnelClear + CrossTunnelBeam;

        /// <summary>The floor and the levels over it.</summary>
        public int LevelCount => 1 + (Levels?.Count ?? 0);

        /// <summary>A front by its number, 1-based; null outside the tower.</summary>
        public PickTowerFront FrontAt(int number) => Fronts != null && number >= 1 && number <= Fronts.Count ? Fronts[number - 1] : null;

        /// <summary>The tunnel across that a front of a side is in, or null.</summary>
        public PickTowerCrossTunnel TunnelAt(PickTowerSide side, int front)
        {
            foreach (var tunnel in CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>())
                if (tunnel != null && tunnel.Side == side && tunnel.Covers(front)) return tunnel;
            return null;
        }

        public double WidthOf(PickTowerFront front) => front?.Width ?? FrontWidth;

        /// <summary>Whether an aisle front has a floor to walk on at a level (1-based).</summary>
        public bool HasFloorAt(int front, int level)
        {
            if (!Floors.IsOn || level < 1 || level >= LevelCount || FrontAt(front)?.Use != PickTowerFrontUse.Aisle) return false;
            foreach (var without in Floors.Without ?? Array.Empty<PickTowerFloorCell>())
                if (without.Front == front && without.Level == level) return false;
            return true;
        }
    }

    internal static class PickTowerLists
    {
        internal static bool Same<T>(IReadOnlyList<T> one, IReadOnlyList<T> other)
        {
            var count = one?.Count ?? 0;
            if (count != (other?.Count ?? 0)) return false;
            for (var i = 0; i < count; i++)
                if (!Equals(one[i], other[i])) return false;
            return true;
        }
    }
}
