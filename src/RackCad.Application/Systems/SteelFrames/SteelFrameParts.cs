using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// One side of a frame in its place: its column whole, as its own page makes it, and where the beam ends there. What it says is measured in the frame, but for <see cref="Parts"/>,
    /// which has the axis of the column at zero.
    /// </summary>
    public sealed class SteelFramePlacedSide
    {
        private readonly StructuralSectionCatalog _catalog;
        private SteelColumnParts _own;

        internal SteelFramePlacedSide(SteelFrameSide side, bool isRight, bool isOver, SteelBeamParts beam, StructuralSectionCatalog catalog)
        {
            (Side, IsRight, IsOver, _catalog) = (side, isRight, isOver, catalog);
            Arrival = SteelFrameParts.ArrivalOf(side.Column);
            Quarters = SteelFrameParts.QuartersOf(side.Column, isOver, catalog);
            Section = SteelColumnSection.Of(SteelColumnTurns.Turned(side.Column, Quarters + (isRight ? 2 : 0)), catalog);
            if (isOver) Overhang = SteelFrameEnds.MiddleOf(beam, isRight) is double middle ? middle - Half - CapMiddle : SteelFrameEditing.StartOverhang;
            else Gap = GapOf(beam);
        }

        public SteelFrameSide Side { get; }

        public bool IsRight { get; }

        /// <summary>«A» at the left and «B» at the right.</summary>
        public string Letter => IsRight ? "B" : "A";

        /// <summary>The beam goes over the column.</summary>
        public bool IsOver { get; }

        /// <summary>To where the beam goes from the column: 1 to the right.</summary>
        public int Towards => IsRight ? -1 : 1;

        /// <summary>How many quarters its column is turned so what it has for the beam looks to it, without the half around of the one at the right.</summary>
        internal int Quarters { get; }

        /// <summary>The section of the column as it stands in the frame.</summary>
        public SteelColumnSection Section { get; }

        /// <summary>The side of the column the beam comes to, as it stands in the frame.</summary>
        public SteelColumnFace Face => IsRight ? SteelColumnFace.Left : SteelColumnFace.Right;

        /// <summary>From the axis of the column to its outer face, and to what the beam comes to: they are not the same when it comes to the web.</summary>
        public double Half => Section.Width / 2;

        public double Contact => Section.Room(Face).Offset;

        /// <summary>The number, among the beams the column is made for, of the one of the frame; null when it is made for none.</summary>
        public int? Arrival { get; }

        /// <summary>What the column is made for, with the beam it was made for; null when it is made for none, or the one of the frame goes over it.</summary>
        public SteelColumnPlacedArrival Placed => IsOver || Arrival is not int at ? null : Parts.ArrivalAt(at);

        public double Axis { get; internal set; }

        /// <summary>How much the column goes to the front so the beam comes to the middle of what it comes to: only an angle does not have it on its axis.</summary>
        public double Shift => IsOver || Section.Room(Face) is not { } room ? 0 : -room.At(0, room.Middle).Z;

        /// <summary>Where the inner face of the column is.</summary>
        public double Inner => Axis + Towards * Half;

        /// <summary>From what the beam comes to, to the end of the beam.</summary>
        public double Gap { get; }

        /// <summary>How much a beam that goes over the column goes past its outer face.</summary>
        public double Overhang { get; }

        /// <summary>Where the beam ends, with what it has there.</summary>
        public double Tip => IsOver ? Axis - Towards * (Half + Overhang) : Axis + Towards * (Contact + Gap);

        /// <summary>The column says how much it goes on over the beam.</summary>
        public bool SaysAbove => !IsOver && Arrival is int at && Side.Column.Arrivals[at].From == SteelColumnFrom.Top;

        /// <summary>How much the column goes on over the beam; none under it.</summary>
        public double Above => IsOver ? 0 : SaysAbove ? Side.Column.Arrivals[Arrival.Value].At : Side.Above;

        /// <summary>The column with the height the frame gives it, as it would be in its own page.</summary>
        public SteelColumn Own { get; private set; }

        /// <summary>Its pieces, as its own page places them.</summary>
        public SteelColumnParts OwnParts => _own ??= SteelColumnParts.Of(Own, _catalog);

        internal SteelColumnParts PartsOf(SteelColumn column) => SteelColumnParts.Of(column, _catalog);

        /// <summary>The same pieces as the column stands in the frame, with its axis at zero.</summary>
        public SteelColumnParts Parts { get; private set; }

        /// <summary>The height of the column, with its base plate and its cap.</summary>
        public double Height => Own.Height;

        /// <summary>The solids of the column in the frame.</summary>
        public IReadOnlyList<SteelColumnPiece> Pieces { get; internal set; } = Array.Empty<SteelColumnPiece>();

        // Where the middle of the holes of the cap is, from the axis of the column to the beam.
        private double CapMiddle => Side.Column.Cap is { Holes: not null } ? Towards * SteelColumnTurns.Turned(Side.Column, Quarters + (IsRight ? 2 : 0)).Cap.MoveX : 0;

        // With its plate the beam needs a little room to go in, and with its angles it has it already (D-25). A beam that rests on something, or is bolted to a plate, is where the holes of
        // both meet; when they cannot, where that piece expects it.
        private double GapOf(SteelBeamParts beam)
        {
            var end = beam.EndAt(IsRight).Kind;
            if (end == SteelBeamEndKind.EndPlate) return SteelFrameEditing.StartGap;
            if (end == SteelBeamEndKind.WebAngles) return 0;
            if (Arrival is not int at) return SteelColumnParts.BeamRoom;
            var arrival = Side.Column.Arrivals[at];
            var usual = SteelColumnParts.ShortOf(arrival) is var room && room > 0 ? room : SteelColumnParts.BeamRoom;
            var (from, isWeb) = arrival switch
            {
                { FlangePlates: { } plates } => ((double?)plates.FromColumn, false),
                { Seat: { } seat } => (seat.FromColumn, false),
                { Bracket: { } bracket } => (bracket.FromColumn, false),
                { Tab: { } tab } => (tab.FromColumn, true),
                _ => (null, false),
            };
            if (from is not double hole) return usual;
            var most = isWeb ? hole : MostGap;
            return beam.GroupHoles.Where(one => SteelFrameEnds.IsWeb(one) == isWeb).Select(one => hole - beam.FromFace(IsRight, one.X)).Where(gap => gap > -1e-6 && gap <= most + 1e-6)
                .Select(gap => (double?)Math.Max(0, Math.Round(gap, 6))).OrderBy(gap => Math.Abs(gap.Value - usual)).FirstOrDefault() ?? usual;
        }

        // How far of the column a beam that rests on something still makes sense.
        private const double MostGap = 2;

        /// <summary>Places the column for a beam with its top there.</summary>
        internal void Place(double top, SteelBeamParts beam)
        {
            var content = Side.Column;
            var height = IsOver ? top - beam.Section.Height - SteelFrameEnds.BearingOf(beam, IsRight) : top + Above;
            // What it has for a beam at its side goes with the one of the frame. When that one goes over it, it stays where it was, or where the column still is.
            var most = height - (content.Cap?.Thickness ?? 0) - 3;
            if (Arrival is int at && content.Arrivals[at] is var arrival && arrival.From == SteelColumnFrom.Bottom && (!IsOver || arrival.At > most))
                content = content with { Arrivals = content.Arrivals.Select((one, index) => index == at ? one with { At = IsOver ? most : top } : one).ToArray() };
            Own = new SteelColumn { Height = height, Content = content };
            Parts = SteelColumnParts.Of(Own with { Content = SteelColumnTurns.Turned(content, Quarters + (IsRight ? 2 : 0)) }, _catalog);
            _own = null;
        }
    }

    /// <summary>
    /// I-88 (ADR-0087): every piece of a frame in its place, worked out once. Its columns and its beam are whole, as their own pages make them (D-80): the frame gives the beam its length and
    /// each column its height, turns what the column has for a beam towards it, and puts the beam where the holes of both meet. It adds nothing to them and takes nothing from them.
    /// Whether their joints agree is of <see cref="SteelFrameCheck"/>, and <see cref="SteelFrameRules"/> says what is wrong with the frame.
    /// </summary>
    public sealed class SteelFrameParts
    {
        private SteelFrameParts(SteelFrame frame, StructuralSectionCatalog catalog, SteelFramePlacedSide left, SteelFramePlacedSide right)
        {
            (Frame, Left, Right) = (frame, left, right);
            Beam = SteelBeamParts.Of(new SteelBeam { Length = Right.Tip - Left.Tip, Content = frame.Content.Beam }, catalog);

            // What goes under the beam does not depend on how high it is: with the clear height, it is asked first.
            var isTop = frame.HeightMode == SteelFrameHeightMode.TopOfBeam;
            Top = isTop ? frame.Height : frame.Height + Beam.Section.Height + Room;
            foreach (var side in Sides) side.Place(Top, Beam);
            Under = Sides.Max(UnderOf);
            if (!isTop)
            {
                Top = frame.Height + Beam.Section.Height + Under;
                foreach (var side in Sides) side.Place(Top, Beam);
            }

            var bodies = 0;
            foreach (var side in Sides) side.Pieces = PiecesOf(side, ref bodies);
            BeamPieces = PiecesOf(ref bodies);
        }

        private const double Room = 48;

        /// <summary>The pieces of that frame, or null when the catalog does not have one of its sections.</summary>
        public static SteelFrameParts Of(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (frame?.Content is not { Left.Column: not null, Right.Column: not null } content || SteelColumnSection.Of(content.Left.Column, catalog) == null || SteelColumnSection.Of(content.Right.Column, catalog) == null) return null;
            // Where the beam ends depends on what it has there, and which of its two halves a hole is in, on its length: it is tried as long as it may be, and then as long as it comes out.
            var length = Math.Max(SteelFrameRules.LeastSpan, frame.Span) + 2 * MostPast;
            for (var pass = 0; ; pass++)
            {
                if (SteelBeamParts.Of(new SteelBeam { Length = length, Content = content.Beam }, catalog) is not { } draft) return null;
                var left = new SteelFramePlacedSide(content.Left, false, SteelFrameEnds.IsOver(draft, content.Left.Column, false), draft, catalog);
                var right = new SteelFramePlacedSide(content.Right, true, SteelFrameEnds.IsOver(draft, content.Right.Column, true), draft, catalog);
                right.Axis = frame.Span + (frame.SpanMode == SteelFrameSpanMode.Faces ? left.Half + right.Half : 0);
                var needed = right.Tip - left.Tip;
                if (pass == 2 || content.Beam.HoleGroups.Count == 0 || !(Math.Abs(needed - length) > 1e-6)) return new SteelFrameParts(frame, catalog, left, right);
                length = Math.Max(1, needed);
            }
        }

        // What a beam goes past the face of the column under it, at most: the largest one of the catalog, and a little.
        private const double MostPast = 60;

        /// <summary>
        /// Which of the beams a column is made for is the one of the frame: of the ones at its right, or of all when there is none there, the highest. The ones that come across the beam its
        /// cap is made for are of other beams. Null when it is made for none.
        /// </summary>
        internal static int? ArrivalOf(SteelColumnContent column)
        {
            var ones = column.Arrivals.Select((arrival, at) => (Arrival: arrival, At: at)).ToArray();
            var right = ones.Where(one => one.Arrival.Face == SteelColumnFace.Right).ToArray();
            if (column.Cap is { Holes: not null, BeamSectionId: not null } cap) ones = ones.Where(one => IsDeep(one.Arrival.Face) == cap.BeamRunsDeep).ToArray();
            return (right.Length > 0 ? right : ones).OrderBy(one => one.Arrival.From == SteelColumnFrom.Top ? 0 : 1).ThenBy(one => one.Arrival.From == SteelColumnFrom.Top ? one.Arrival.At : -one.Arrival.At)
                .Select(one => (int?)one.At).FirstOrDefault();
        }

        /// <summary>A beam that comes to that side runs from the back of the column to its front.</summary>
        internal static bool IsDeep(SteelColumnFace face) => face is SteelColumnFace.Front or SteelColumnFace.Back;

        /// <summary>
        /// How a column stands in the frame: with the side it has for a beam towards the one of the frame, or as its cap says that beam runs. One that says neither looks at it with a flange
        /// or, a tube, with its short wall.
        /// </summary>
        internal static int QuartersOf(SteelColumnContent column, bool isOver, StructuralSectionCatalog catalog)
        {
            if (!isOver && ArrivalOf(column) is int at)
                return column.Arrivals[at].Face switch { SteelColumnFace.Right => 0, SteelColumnFace.Front => 1, SteelColumnFace.Left => 2, _ => 3 };
            if (column.Cap is { Holes: not null, BeamSectionId: not null } cap) return cap.BeamRunsDeep ? 1 : 0;
            if (column.Arrivals.Any(one => one.Face == SteelColumnFace.Right)) return 0; // the beam that now goes over it came to that side
            return SteelColumnSection.Of(column, catalog) is { } section && (section.TakesStiffeners && section.Room(SteelColumnFace.Right).IsWeb || section.IsTube && section.Width < section.Deep - 1e-9) ? 1 : 0;
        }

        public SteelFrame Frame { get; }

        public SteelFramePlacedSide Left { get; }

        public SteelFramePlacedSide Right { get; }

        public IEnumerable<SteelFramePlacedSide> Sides
        {
            get
            {
                yield return Left;
                yield return Right;
            }
        }

        public SteelFramePlacedSide SideAt(bool isRight) => isRight ? Right : Left;

        /// <summary>The beam, from tip to tip.</summary>
        public SteelBeamParts Beam { get; }

        /// <summary>The top of the beam, and its bottom.</summary>
        public double Top { get; }

        public double Bottom => Top - Beam.Section.Height;

        /// <summary>What goes down the most under the beam, of its two joints.</summary>
        public double Under { get; }

        /// <summary>What is left to go through, under the beam and its joints.</summary>
        public double Clear => Bottom - Under;

        /// <summary>Between the axes of its columns.</summary>
        public double SpanOfAxes => Right.Axis;

        /// <summary>Between the inner faces of its columns.</summary>
        public double SpanOfFaces => Right.Inner - Left.Inner;

        /// <summary>Its two columns are the same one.</summary>
        public bool AreColumnsEqual => Equals(Left.Side, Right.Side);

        /// <summary>Its two joints are the same one: their columns are, and so is what the beam has at its two ends.</summary>
        public bool AreJointsEqual => AreColumnsEqual && Left.IsOver == Right.IsOver && SteelFrameEnds.AreEqual(Beam, Left.IsOver);

        /// <summary>The solids of the beam, with what is welded or bolted to it in the shop.</summary>
        public IReadOnlyList<SteelColumnPiece> BeamPieces { get; }

        public IEnumerable<SteelColumnPiece> Pieces => Left.Pieces.Concat(Right.Pieces).Concat(BeamPieces);

        // How much what the joint has goes down under the beam. Over a column only the gussets of its cap do: the cap is by the column.
        private double UnderOf(SteelFramePlacedSide side)
        {
            if (side.IsOver)
                return side.Side.Column.Gussets.Where(gusset => gusset.IsAtTop).Select(gusset => gusset.Tall).DefaultIfEmpty(0).Max() is var tall && tall > 0 ? Bottom - side.Height + (side.Side.Column.Cap?.Thickness ?? 0) + tall : 0;
            var ofBeam = Beam.Plates.Where(plate => plate.IsRight == side.IsRight).Select(plate => plate.Box.MinY)
                .Concat(Beam.Gussets.Where(gusset => gusset.IsRight == side.IsRight).SelectMany(gusset => gusset.Triangle).Select(point => point.Y))
                .Concat(Beam.GussetPlates.Where(plate => plate.IsRight == side.IsRight).SelectMany(plate => plate.Outline).Select(point => point.Y)).Select(y => -Beam.Section.Height - y);
            var ofColumn = side.Placed is { Arrival.Kind: SteelColumnArrivalKind.Seat or SteelColumnArrivalKind.Bracket or SteelColumnArrivalKind.FlangePlates } placed ? Bottom - placed.From : 0;
            return Math.Round(ofBeam.Append(ofColumn).Append(0).Max(), 6);
        }

        // ------------------------------------------------------------------ the solids

        internal static SteelColumnPiece Moved(SteelColumnPiece piece, SteelPoint by) => piece with
        {
            Base = piece.Base.Select(point => point + by).ToArray(), Drills = piece.Drills.Select(drill => drill with { Middle = drill.Middle + by }).ToArray(),
        };

        // What fills the room between the beam and the plate over it is there with the beam; the beams of the pages of the columns are not.
        private static IReadOnlyList<SteelColumnPiece> PiecesOf(SteelFramePlacedSide side, ref int bodies)
        {
            var pieces = side.Parts.Pieces.Where(piece => piece.Kind != SteelColumnPieceKind.Beam && (piece.Kind != SteelColumnPieceKind.Shim || !side.IsOver && piece.Of == side.Arrival)).ToArray();
            var before = bodies;
            bodies += pieces.Max(piece => piece.Body);
            return pieces.Select(piece => Moved(piece, new SteelPoint(side.Axis, 0, side.Shift)) with { Body = piece.Body + before }).ToArray();
        }

        private IReadOnlyList<SteelColumnPiece> PiecesOf(ref int bodies)
        {
            var body = bodies;
            var pieces = SteelFrameBeam.PiecesOf(Beam, () => ++body).Select(piece => Moved(piece, new SteelPoint(Left.Tip, Top, 0))).ToArray();
            bodies = body;
            return pieces;
        }

        internal static SteelColumnPiece Box(SteelColumnPieceKind kind, int of, int body, double x0, double x1, double y0, double y1, double z0, double z1, IEnumerable<SteelColumnDrill> drills = null) =>
            new SteelColumnPiece(kind, of, body, new[]
            {
                new SteelPoint(Math.Min(x0, x1), y0, z0), new SteelPoint(Math.Max(x0, x1), y0, z0), new SteelPoint(Math.Max(x0, x1), y0, z1), new SteelPoint(Math.Min(x0, x1), y0, z1),
            }, new SteelPoint(0, y1 - y0, 0)) { Drills = drills?.ToArray() ?? Array.Empty<SteelColumnDrill>() };
    }
}
