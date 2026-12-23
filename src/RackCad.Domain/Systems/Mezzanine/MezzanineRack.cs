using System;
using System.Collections.Generic;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Domain.Systems.Mezzanine
{
    /// <summary>I-78 (Lote 5, ADR-0077): what a line of the mezzanine is: a rack (cabeceras) or a line of single posts.</summary>
    public enum MezzanineLineKind
    {
        Rack = 0,
        Posts = 1,
    }

    /// <summary>The larguero of a level or of a face of a floor.</summary>
    public enum MezzanineBeam
    {
        /// <summary>Escalón: it carries what is on the side of its line.</summary>
        Step = 0,

        /// <summary>Escalón invertido: it carries the floor of the aisle.</summary>
        Inverted = 1,

        /// <summary>Escalón con ángulo: it carries a floor on each side.</summary>
        WithAngle = 2,

        /// <summary>Tubo 1.9".</summary>
        Tube = 3,

        /// <summary>No larguero there.</summary>
        None = 4,
    }

    /// <summary>What rests on the largueros of a load level.</summary>
    public enum MezzanineSurface
    {
        Grating = 0,
        Sheet = 1,
        Mdf = 2,
        None = 3,
    }

    /// <summary>What a floor is covered with.</summary>
    public enum MezzanineDeck
    {
        Chipboard = 0,
        Sheet = 1,
        Grating = 2,
        Mdf = 3,
        Resindek = 4,

        /// <summary>Losacero: the steel deck with its concrete.</summary>
        SteelDeck = 5,
    }

    /// <summary>Whether a front has floor inside the rack at the height of a floor.</summary>
    public enum MezzanineInside
    {
        /// <summary>The rule: it has, unless there are load levels right above that floor.</summary>
        Automatic = 0,
        Yes = 1,
        No = 2,
    }

    /// <summary>What is between two lines: an aisle, that may have floor, or the separators of two racks back to back.</summary>
    public enum MezzanineAisleUse
    {
        Aisle = 0,
        Separator = 1,
    }

    /// <summary>What holds the floor of an aisle.</summary>
    public enum MezzanineAisleSupport
    {
        /// <summary>Cargadores of sheet steel between the two faces, several per front.</summary>
        Joists = 0,

        /// <summary>One beam from post to post.</summary>
        Beam = 1,
    }

    public enum MezzanineAccessKind
    {
        Stair = 0,
        PalletGate = 1,
    }

    /// <summary>The side of the mezzanine an access is at, as its plan is read: the first line is the one at the top.</summary>
    public enum MezzanineSide
    {
        Left = 0,
        Right = 1,
        Top = 2,
        Bottom = 3,
    }

    /// <summary>What there is where an aisle ends, or at the face of a front.</summary>
    public enum MezzanineEnd
    {
        /// <summary>The railing of the mezzanine closes it.</summary>
        Railing = 0,

        Door = 1,

        Elevator = 2,

        /// <summary>Another mezzanine, on which the aisle goes on.</summary>
        Mezzanine = 3,

        Wall = 4,

        /// <summary>Anything else: no railing, and nothing drawn.</summary>
        Other = 5,

        /// <summary>A way through with nothing in it.</summary>
        Entrance = 6,
    }

    /// <summary>What the railing is made of.</summary>
    public enum MezzanineRailingKind
    {
        /// <summary>Only the posts that rise over the last floor.</summary>
        Posts = 0,

        /// <summary>Rails from post to post on every floor: separators across the ends of the aisles and largueros along the lines.</summary>
        Rails = 1,
    }

    /// <summary>How the largueros of the railing go over a floor or over the ground.</summary>
    public enum MezzanineRailBeams
    {
        None = 0,

        /// <summary>As a railing: so many, from the floor to a height over it.</summary>
        Railing = 1,

        /// <summary>To brace the posts: evenly up to the next floor, no further from each other than a clear.</summary>
        Bracing = 2,
    }

    /// <summary>The separator the railing has across the end of an aisle.</summary>
    public enum MezzanineSeparator
    {
        /// <summary>The one of the formed cabeceras.</summary>
        Formed = 0,

        /// <summary>The one of the structural cabeceras.</summary>
        Structural = 1,
    }

    /// <summary>The face of a line: <see cref="Up"/> gives to the aisle before it (the front one of its cabeceras), <see cref="Down"/> to the one after it.</summary>
    public enum MezzanineFace
    {
        Up = 0,
        Down = 1,
    }

    /// <summary>One floor: the height its larguero is at, the peralte of that larguero and what covers it (inches).</summary>
    public sealed record MezzanineFloor(double Height, double BeamPeralte, MezzanineDeck Deck);

    /// <summary>One load level of a front: how far its larguero is above the one below (or above the ground), the larguero and what rests on it.</summary>
    public sealed record MezzanineLevel(double Separation, MezzanineBeam Beam, double BeamPeralte, MezzanineSurface Surface);

    /// <summary>Where the levels of a type of front came from: a template of the drawing or a front of a Selectivo of the drawing.</summary>
    public enum MezzanineSourceKind
    {
        Template = 0,
        Selective = 1,
    }

    /// <summary>The link of a type of front: the template, or the rack and its front (1-based). <see cref="Name"/> is how it is shown.</summary>
    public sealed record MezzanineLevelSource(MezzanineSourceKind Kind, string Id, int Front, string Name);

    /// <summary>One larguero of a source: its height from the ground, what it is and what rests on it.</summary>
    public sealed record MezzanineSourceLevel(double Y, MezzanineBeam Beam, double BeamPeralte, MezzanineSurface Surface);

    /// <summary>
    /// A type of front: the load levels of each section (the one under Floor 1, the ones between floors and the one above the last: one more than
    /// the floors) and whether it has floor inside at each floor. A type with no levels is a passage or a column of the building.
    /// </summary>
    public sealed record MezzanineFrontType(string Id, string Name, string Code, int Color, MezzanineLevelSource Source,
        IReadOnlyList<IReadOnlyList<MezzanineLevel>> Sections, IReadOnlyList<MezzanineInside> Inside)
    {
        /// <summary>The levels of <see cref="Source"/> as it had them when they were taken: the sections are cut again from them when the floors change. Empty without a source.</summary>
        public IReadOnlyList<MezzanineSourceLevel> SourceLevels { get; init; } = Array.Empty<MezzanineSourceLevel>();
    }

    /// <summary>
    /// A cabecera of the mezzanine, or a single post. <see cref="AutoHeight"/>: as high as the floors ask. <see cref="Reinforcement"/> is how high the
    /// reinforcement of its posts goes, 0 for none; <see cref="WholeReinforcement"/>, the whole post. <see cref="Recipe"/> is a cabecera edited in its
    /// editor, which then rules everything but the depth and the peralte (and the height, when it is automatic); null for the calculated one. It is a
    /// value: whoever edits it works on a copy.
    /// </summary>
    public sealed record MezzanineFrame(string Id, string Name, string PostId, bool AutoHeight, double Height, double Reinforcement,
        bool WholeReinforcement, double PanelClear, string PlateId, RackFrameConfiguration Recipe = null);

    /// <summary>
    /// A line of the mezzanine. <see cref="Id"/> is a number no other line has: the views of a line are found by it. <see cref="Cells"/> has
    /// one entry per cell: the id of its type of front, <see cref="MezzanineRack.PostCell"/> in a line of posts, or null where the line has nothing. <see cref="FrameId"/> is the cabecera (or the post) of all its posts but <see cref="OtherPosts"/>
    /// (1-based), which take <see cref="OtherFrameId"/>.
    /// </summary>
    public sealed record MezzanineLine(int Id, string Name, MezzanineLineKind Kind, IReadOnlyList<string> Cells, string FrameId, double Depth,
        bool RailLeft, bool RailRight, IReadOnlyList<int> OtherPosts, string OtherFrameId);

    /// <summary>The cargadores that hold a floor, evenly spread in each front: <see cref="PerCell"/> of them or, by distance, as many as leave no more than <see cref="Distance"/> from one to the next.</summary>
    public sealed record MezzanineJoists(bool ByDistance, int PerCell, double Distance);

    /// <summary>
    /// What is before a line (and after the last one): the aisles are one more than the lines, and the first and the last are the edges of the
    /// mezzanine, whose floors say where the edge gives to another structure with floor. <see cref="Floors"/>: by cell, one answer per floor.
    /// </summary>
    public sealed record MezzanineAisle(double Width, MezzanineAisleUse Use, MezzanineAisleSupport Support, MezzanineJoists Joists, IReadOnlyList<IReadOnlyList<bool>> Floors)
    {
        /// <summary>What there is at its left end, one answer per floor.</summary>
        public IReadOnlyList<MezzanineEnd> Left { get; init; } = Array.Empty<MezzanineEnd>();

        /// <summary>What there is at its right end, one answer per floor.</summary>
        public IReadOnlyList<MezzanineEnd> Right { get; init; } = Array.Empty<MezzanineEnd>();
    }

    /// <summary>A larguero of a floor chosen by hand, at one face of one front.</summary>
    public sealed record MezzanineBeamOverride(int LineId, int Cell, int Floor, MezzanineFace Face, MezzanineBeam Beam);

    /// <summary>
    /// What there is at a face of a front in place of the railing, at a floor or, with -1, at the ground. The fronts that have none of these carry the railing wherever the
    /// mezzanine has one.
    /// </summary>
    public sealed record MezzanineOpening(int LineId, int Cell, int Floor, MezzanineFace Face, MezzanineEnd End);

    /// <summary>
    /// What the railing has over the ground or over a floor. <see cref="Separators"/>: how many go across the end of an aisle, none over the ground. Separators and, as
    /// a railing, <see cref="Beams"/> largueros go one over another: the lowest as close to the floor as it can be, the upper edge of the highest at
    /// <see cref="Top"/> over the floor and the others evenly between them. To brace, the largueros go no further than <see cref="Clear"/> from each other.
    /// </summary>
    public sealed record MezzanineRailLevel(int Separators, MezzanineRailBeams BeamsBy, int Beams, double Top, double Clear);

    /// <summary>
    /// The railing: how far the post rises above its cabecera over the last floor, and whether it goes on the long faces with no floor in front and at the
    /// ends of the lines and of the aisles. The others are the ones of its rails, in a railing that has them.
    /// </summary>
    public sealed record MezzanineRailing(double Rise, bool LongFaces, bool Ends)
    {
        public MezzanineRailingKind Kind { get; init; }

        /// <summary>What it has over the ground and over each floor, from the ground up: one more than the floors.</summary>
        public IReadOnlyList<MezzanineRailLevel> Levels { get; init; } = Array.Empty<MezzanineRailLevel>();

        /// <summary>The rails across the end of an aisle.</summary>
        public MezzanineSeparator Separator { get; init; }

        /// <summary>The rails along a line.</summary>
        public MezzanineBeam Beam { get; init; }

        public double BeamPeralte { get; init; } = 3;
    }

    /// <summary>
    /// A stair or a pallet gate. <see cref="At"/> is the line it is next to (at the left and the right; with <see cref="InAisle"/>, the aisle it gives to) or
    /// the cell (at the top and the bottom), from 0. <see cref="From"/> and <see cref="To"/> are floors, 0 the ground; a gate only has <see cref="To"/>.
    /// </summary>
    public sealed record MezzanineAccess(string Id, MezzanineAccessKind Kind, string Name, MezzanineSide Side, int At, int From, int To, double Width)
    {
        /// <summary>Whether an access at the left or the right is at the end of an aisle, which it leaves open.</summary>
        public bool InAisle { get; init; }
    }

    /// <summary>The parrilla of the levels that carry one: its front and how many go per level.</summary>
    public sealed record MezzanineGrating(double Front, int PerLevel);

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): a modular mezzanine, one immutable value: cells along, lines across. It holds what the user decides, never what is
    /// calculated from it (<c>MezzanineRules</c> in Application). Inches.
    /// </summary>
    public sealed record MezzanineRack
    {
        /// <summary>What a line of posts has in a cell with a front.</summary>
        public const string PostCell = "poste";

        public string Name { get; init; } = string.Empty;

        /// <summary>The length of the larguero of every cell that does not say its own.</summary>
        public double BeamLength { get; init; }

        /// <summary>The length of the larguero of each cell, one per cell; null where it is <see cref="BeamLength"/>.</summary>
        public IReadOnlyList<double?> CellLengths { get; init; } = Array.Empty<double?>();

        /// <summary>The depth a new line takes.</summary>
        public double Depth { get; init; }

        /// <summary>The peralte of every post of the mezzanine: one, so the cells of all the lines stay in step.</summary>
        public double PostPeralte { get; init; }

        public IReadOnlyList<MezzanineFloor> Floors { get; init; } = Array.Empty<MezzanineFloor>();

        public IReadOnlyList<MezzanineFrontType> Types { get; init; } = Array.Empty<MezzanineFrontType>();

        public IReadOnlyList<MezzanineFrame> Frames { get; init; } = Array.Empty<MezzanineFrame>();

        public IReadOnlyList<MezzanineFrame> Posts { get; init; } = Array.Empty<MezzanineFrame>();

        public IReadOnlyList<MezzanineLine> Lines { get; init; } = Array.Empty<MezzanineLine>();

        /// <summary>The highest <see cref="MezzanineLine.Id"/> ever given: a new line never takes the one of a line that went, whose views may still be drawn.</summary>
        public int LastLineId { get; init; }

        public IReadOnlyList<MezzanineAisle> Aisles { get; init; } = Array.Empty<MezzanineAisle>();

        public IReadOnlyList<MezzanineBeamOverride> Overrides { get; init; } = Array.Empty<MezzanineBeamOverride>();

        /// <summary>The fronts whose faces are closed by something that is not the railing, or left open.</summary>
        public IReadOnlyList<MezzanineOpening> Openings { get; init; } = Array.Empty<MezzanineOpening>();

        public MezzanineRailing Railing { get; init; } = new MezzanineRailing(0, false, false);

        public IReadOnlyList<MezzanineAccess> Accesses { get; init; } = Array.Empty<MezzanineAccess>();

        public MezzanineGrating Grating { get; init; } = new MezzanineGrating(0, 0);

        /// <summary>What holds the floor inside a rack.</summary>
        public MezzanineJoists InsideJoists { get; init; } = new MezzanineJoists(false, 0, 0);

        /// <summary>How many separators each cabecera has where two racks go back to back.</summary>
        public int SeparatorsPerFrame { get; init; }

        /// <summary>Whether a nylon net goes around the mezzanine.</summary>
        public bool Net { get; init; }

        /// <summary>I-91: how many dimensions its views draw. Estándar, the ones every mezzanine had before, unless the user chooses another.</summary>
        public DimensionDetail Dimensions { get; init; } = DimensionDetail.Standard;

        /// <summary>I-91 (ADR-0035): the families of view that draw them, frontales, cortes y laterales and plantas; null is all of them.</summary>
        public DimensionViewVisibility? DimensionViews { get; init; }

        /// <summary>How many cells it has along: the same in every line, every aisle and <see cref="CellLengths"/>.</summary>
        public int CellCount => CellLengths.Count;

        public int FloorCount => Floors.Count;
    }
}
