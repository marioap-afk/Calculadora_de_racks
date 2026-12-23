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
    /// One side of a frame in its place: its column whole, with what its joint puts on it, and where the beam ends there. What it says is measured in the frame, but for
    /// <see cref="Parts"/>, which has the axis of the column at zero.
    /// </summary>
    public sealed class SteelFramePlacedSide
    {
        internal SteelFramePlacedSide(SteelFrameSide side, bool isRight, SteelColumnContent column, SteelColumnSection section, SteelBeamSection beam)
        {
            (Side, IsRight, Own, Section) = (side, isRight, column, section);
            Joint = SteelFrameJoints.Resolve(side.Joint, section, beam, column.Cap);
            EndPlate = Joint.EndPlate == null ? null : SteelFrameJoints.ShapeOf(Joint.EndPlate, beam);
        }

        public SteelFrameSide Side { get; }

        public bool IsRight { get; }

        /// <summary>«A» at the left and «B» at the right.</summary>
        public string Letter => IsRight ? "B" : "A";

        /// <summary>Its column as it stands in the frame, with the base of the frame but without its joint.</summary>
        internal SteelColumnContent Own { get; }

        public SteelColumnSection Section { get; }

        /// <summary>Its joint, with every measure.</summary>
        public SteelFrameJoint Joint { get; }

        /// <summary>The plate at the end of the beam; null in the joints without it.</summary>
        public SteelFramePlateShape EndPlate { get; }

        /// <summary>To where the beam goes from the column: 1 to the right.</summary>
        public int Towards => IsRight ? -1 : 1;

        /// <summary>From the axis of the column to its face.</summary>
        public double Half => Section.Width / 2;

        public double Axis { get; internal set; }

        /// <summary>The face of the column the beam comes to.</summary>
        public double Face => Axis + Towards * Half;

        /// <summary>Where the beam ends, with what it has there.</summary>
        public double Tip => SteelFrameJoints.IsOver(Joint.Kind) ? Axis - Towards * (Half + Joint.Over.Overhang) : Face + Towards * (Joint.Kind == SteelFrameJointKind.WebAngles ? 0 : Joint.Gap);

        /// <summary>The column with what the joint puts on it, as far as a column can say it.</summary>
        public SteelColumnParts Parts { get; internal set; }

        /// <summary>The number of the beam of the frame among the ones that arrive at the column; null when it goes over it.</summary>
        public int? Arrival { get; internal set; }

        /// <summary>The beams of the template of the column that are not there because the one of the frame comes to that side.</summary>
        public int Replaced { get; internal set; }

        /// <summary>The first group of stiffeners, and of holes, of the column that is of the joint.</summary>
        internal int FirstStiffener { get; set; }

        internal int FirstGroup { get; set; }

        /// <summary>The height of the column, with its base plate and its cap.</summary>
        public double Height => Parts.Column.Height;

        /// <summary>The cap it has at last: the one of its template, the one of the frame or the one of the joint; null for none.</summary>
        public SteelColumnCap Cap => Parts.Column.Content.Cap;

        /// <summary>The cap and the upper plate of the joint are one piece.</summary>
        public bool IsCapExtended => Joint.Kind == SteelFrameJointKind.FlangePlates && !Side.Top.GoesOn;

        /// <summary>The cap is not the one of the column.</summary>
        internal bool IsCapOfFrame => SteelFrameJoints.IsOver(Joint.Kind) || !Side.Top.GoesOn;

        /// <summary>The holes of the cap of a beam that goes over it, from the axis of the column.</summary>
        public IReadOnlyList<(double X, double Z)> CapHoles { get; internal set; } = Array.Empty<(double, double)>();

        /// <summary>The heights of the stiffeners of the joint: in front of what pushes and, when the column goes on, of what pulls.</summary>
        public IReadOnlyList<double> StiffenerHeights { get; internal set; } = Array.Empty<double>();

        /// <summary>How far the gussets under the cap go: to near its edge.</summary>
        public double CapGussetAlong => Joint.Over?.CapGusset == null ? 0 : Math.Max(0.5, Math.Floor((Joint.Over.CapAlong.Value / 2 - Half - 0.25) * 8 + 1e-6) / 8);

        /// <summary>The solids of the column in the frame, with what the joint puts on it.</summary>
        public IReadOnlyList<SteelColumnPiece> Pieces { get; internal set; } = Array.Empty<SteelColumnPiece>();
    }

    /// <summary>
    /// I-88 (ADR-0087): every piece of a frame in its place, worked out once. Its columns and its beam are the ones of their own pages with what the joints put on them, so a base, a
    /// seat, a tab, the angles or a haunch are placed, counted and checked by the same rules; here are the measures of the frame, the holes two pieces share, and the few pieces that
    /// only a frame has. It places whatever the frame says: <see cref="SteelFrameRules"/> says what is wrong with it.
    /// </summary>
    public sealed class SteelFrameParts
    {
        /// <summary>How much the upper corner of a stiffener, or of a haunch, is cut.</summary>
        internal const double Clip = 0.75;

        private SteelFrameParts(SteelFrame frame, StructuralSectionCatalog catalog, SteelBeamSection beam, SteelFramePlacedSide left, SteelFramePlacedSide right)
        {
            Frame = frame;
            Left = left;
            Right = right;
            Right.Axis = frame.Span + (frame.SpanMode == SteelFrameSpanMode.Faces ? left.Half + right.Half : 0);
            Under = Math.Max(UnderOf(left, beam, catalog), UnderOf(right, beam, catalog));
            Top = frame.HeightMode == SteelFrameHeightMode.TopOfBeam ? frame.Height : frame.Height + beam.Height + Under;
            Beam = SteelBeamParts.Of(BeamOf(beam), catalog);
            foreach (var side in Sides) Place(side, catalog);
            var bodies = 0;
            foreach (var side in Sides) side.Pieces = PiecesOf(side, ref bodies);
            BeamPieces = PiecesOf(ref bodies);
        }

        /// <summary>The pieces of that frame, or null when the catalog does not have one of its sections or an angle of its joints.</summary>
        public static SteelFrameParts Of(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (frame?.Content is not { Left: not null, Right: not null } content || BeamSectionOf(content.Beam, catalog) is not { } beam) return null;
            var sides = new[] { false, true }.Select(isRight => SideOf(content.SideAt(isRight), isRight, beam, catalog)).ToArray();
            return sides.Any(side => side == null || SeatOf(side.Joint) is { } id && LegsOf(id, catalog) == null) ? null : new SteelFrameParts(frame, catalog, beam, sides[0], sides[1]);
        }

        // The beam of a frame has its web upright.
        private static SteelBeamContent Upright(SteelBeamContent beam) => beam with { Rotation = 0, Mirrored = false };

        internal static SteelBeamSection BeamSectionOf(SteelBeamContent beam, StructuralSectionCatalog catalog) => beam == null ? null : SteelBeamSection.Of(Upright(beam), catalog);

        /// <summary>The column of a side as it stands in the frame, with a flange towards the beam and with the base of the frame.</summary>
        internal static SteelColumnContent ColumnOf(SteelFrameSide side, bool isRight, StructuralSectionCatalog catalog)
        {
            if (side?.Column?.Rotation is not (0 or 90 or 180 or 270) || SteelColumnSection.Of(side.Column, catalog) is not { } section) return null;
            var column = SteelColumnTurns.Turned(side.Column, section.TakesStiffeners && section.Room(SteelColumnFace.Right).IsWeb || section.IsTube && section.Width < section.Deep - 1e-9 ? 1 : 0);
            if (side.Base is { } own) column = column with { Base = own.Plate, Gussets = own.Gusset == null ? Array.Empty<SteelColumnGusset>() : new[] { own.Gusset } };
            return SteelColumnTurns.Turned(column, isRight ? 2 : 0);
        }

        private static SteelFramePlacedSide SideOf(SteelFrameSide side, bool isRight, SteelBeamSection beam, StructuralSectionCatalog catalog) =>
            ColumnOf(side, isRight, catalog) is { } column && side.Joint != null && side.Top != null ? new SteelFramePlacedSide(side, isRight, column, SteelColumnSection.Of(column, catalog), beam) : null;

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

        /// <summary>The beam, from tip to tip, with its ends as the joints leave them. What the joints add to its stiffeners and its holes comes after what is of its template.</summary>
        public SteelBeamParts Beam { get; }

        /// <summary>The top of the beam.</summary>
        public double Top { get; }

        /// <summary>What goes down the most under the beam, of its two joints.</summary>
        public double Under { get; }

        /// <summary>What is left to go through, under the beam and its joints.</summary>
        public double Clear => Top - Beam.Section.Height - Under;

        /// <summary>How much the cap of a beam that goes over its column goes down more than <see cref="Clear"/> says: it is only by the column, and the clear height is the one of the beam.</summary>
        public double CapsUnder => Math.Max(0, Sides.Where(side => side.Joint.Over is { } over && over.CapAlong / 2 > side.Half + 1e-6).Select(side => BearingOf(side.Joint) + side.Joint.Over.CapThickness).DefaultIfEmpty(0).Max() - Under);

        /// <summary>Between the axes of its columns.</summary>
        public double SpanOfAxes => Right.Axis;

        /// <summary>Between the inner faces of its columns.</summary>
        public double SpanOfFaces => Right.Face - Left.Face;

        /// <summary>The solids of the beam, with what is welded or bolted to it in the shop.</summary>
        public IReadOnlyList<SteelColumnPiece> BeamPieces { get; }

        public IEnumerable<SteelColumnPiece> Pieces => Left.Pieces.Concat(Right.Pieces).Concat(BeamPieces);

        // ------------------------------------------------------------------ the measures

        private static string SeatOf(SteelFrameJoint joint) => joint.Seat?.SectionId ?? joint.Angles?.SectionId;

        internal static (double Long, double Short, double Thickness)? LegsOf(string sectionId, StructuralSectionCatalog catalog) =>
            !string.IsNullOrWhiteSpace(sectionId) && catalog.TryGetById(sectionId, out var section) && section.Dimensions is AngleSectionDimensions { LongLeg: double longLeg, ShortLeg: double shortLeg, Thickness: double thickness }
                ? (longLeg, shortLeg, thickness) : null;

        // How much what the joint has goes down under the beam.
        private static double UnderOf(SteelFramePlacedSide side, SteelBeamSection beam, StructuralSectionCatalog catalog)
        {
            var joint = side.Joint;
            switch (joint.Kind)
            {
                case SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate: return Math.Max(0, side.EndPlate.Height - joint.EndPlate.Above - beam.Height);
                case SteelFrameJointKind.FlangePlates: return joint.FlangePlates.Thickness;
                case SteelFrameJointKind.Seat: return LegsOf(joint.Seat.SectionId, catalog) is { } legs ? joint.Seat.LongLegUp ? legs.Long : legs.Short : 0;
                case SteelFrameJointKind.Bracket: return joint.Bracket.Thickness + joint.Bracket.RibHeight;
                default: return joint.Over?.CapGusset is { } gusset ? BearingOf(joint) + joint.Over.CapThickness + gusset.Tall : 0;
            }
        }

        private static double BearingOf(SteelFrameJoint joint) => joint.Over?.Bearing?.Thickness ?? 0;

        // Where the column ends, with its cap.
        private double EndOf(SteelFramePlacedSide side)
        {
            var (joint, top) = (side.Joint, side.Side.Top);
            return SteelFrameJoints.IsOver(joint.Kind) ? Top - Beam.Section.Height - BearingOf(joint) : top.Above is double above ? Top + above
                : joint.FlangePlates is { } plates ? Top + plates.Shim + plates.Thickness : Top + top.CapThickness;
        }

        private static SteelColumnCap CapOf(SteelFramePlacedSide side)
        {
            var (joint, section) = (side.Joint, side.Section);
            if (joint.Over is { } over) return new SteelColumnCap { Width = over.CapAlong.Value, Depth = over.CapAcross.Value, Thickness = over.CapThickness };
            if (side.Side.Top.GoesOn) return side.Own.Cap;
            var (width, depth) = (Math.Ceiling(section.Width + 1 - 1e-9), Math.Ceiling(section.Deep + 1 - 1e-9));
            return joint.FlangePlates is { } plates ? new SteelColumnCap { Width = width, Depth = Math.Max(depth, plates.Width.Value), Thickness = plates.Thickness }
                : new SteelColumnCap { Width = width, Depth = depth, Thickness = side.Side.Top.CapThickness };
        }

        // ------------------------------------------------------------------ the beam

        private SteelBeam BeamOf(SteelBeamSection section)
        {
            var template = Upright(Frame.Content.Beam);
            return new SteelBeam
            {
                Length = Right.Tip - Left.Tip,
                Content = new SteelBeamContent
                {
                    SectionId = template.SectionId, Left = EndOf(Left, section), Right = EndOf(Right, section),
                    Stiffeners = template.Stiffeners.Concat(Sides.SelectMany(StiffenersOf)).ToArray(),
                    Gussets = Sides.Where(side => side.Joint.EndPlate?.Haunch != null).Select(HaunchOf).ToArray(),
                    HoleGroups = template.HoleGroups.Concat(Sides.SelectMany(side => HolesOf(side, section))).ToArray(),
                },
            };
        }

        private static SteelBeamEnd EndOf(SteelFramePlacedSide side, SteelBeamSection section)
        {
            var joint = side.Joint;
            if (joint.EndPlate is { } plate)
                return new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate
                {
                    Width = side.EndPlate.Width, Height = side.EndPlate.Height, Thickness = plate.Thickness, HeightMode = SteelBeamPlateHeight.AboveTop, HeightOffset = plate.Above,
                });
            if (joint.Angles is { } angles)
                return new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, new SteelBeamWebAngles
                {
                    SectionId = angles.SectionId, LongLegOnWeb = angles.LongLegOnWeb, AtBothSides = angles.AtBothSides, Height = angles.Height.Value, Setback = joint.Gap, IsBolted = angles.IsBolted,
                    HoleDiameter = angles.HoleDiameter, Rows = angles.Rows.Value, Pitch = angles.Pitch, FirstRow = angles.FirstRow, WebGage = angles.WebGage, OtherGage = angles.OtherGage,
                });
            if (joint.Over is { Bearing: { } bearing } over)
                return new SteelBeamEnd(SteelBeamEndKind.BearingPlate, new SteelBeamPlate
                {
                    Width = bearing.Across.Value, Height = bearing.Along.Value, Thickness = bearing.Thickness, FromEnd = over.Overhang + side.Half - bearing.Along.Value / 2,
                });
            return SteelBeamEnd.Nothing;
        }

        private static SteelBeamFrom FromOf(SteelFramePlacedSide side) => side.IsRight ? SteelBeamFrom.RightEnd : SteelBeamFrom.LeftEnd;

        private static SteelBeamGusset HaunchOf(SteelFramePlacedSide side) => side.Joint.EndPlate.Haunch is { } haunch ? new SteelBeamGusset
        {
            Ends = side.IsRight ? SteelBeamGussetEnds.Right : SteelBeamGussetEnds.Left, Place = SteelBeamGussetPlace.Below, Count = 1, Thickness = haunch.Thickness, Along = haunch.Along, Tall = haunch.Tall,
            Plate = new SteelBeamGussetPlate(haunch.PlateThickness),
        } : null;

        // Over the flanges of the column, and never past the end of the beam.
        private static IEnumerable<SteelBeamStiffener> StiffenersOf(SteelFramePlacedSide side)
        {
            if (side.Joint is not { Over: { } over, StiffenerThickness: double thickness }) yield break;
            var (axis, off) = (side.Half + over.Overhang, side.Half - SteelFrameJoints.WallOf(side.Section) / 2);
            var first = Math.Max(axis - off, thickness / 2);
            yield return new SteelBeamStiffener { From = FromOf(side), At = first, Count = 2, Spacing = axis + off - first, Thickness = thickness, Clip = Clip };
        }

        // The holes of the beam the joint asks for, from the end of the beam: the same ones of what it is bolted to.
        private static IEnumerable<SteelBeamHoleGroup> HolesOf(SteelFramePlacedSide side, SteelBeamSection beam)
        {
            var (joint, from) = (side.Joint, FromOf(side));
            SteelBeamHoleGroup Flange(SteelBeamHolePlace place, double diameter, double gage, double at, int columns = 1, double spacing = 0) =>
                new SteelBeamHoleGroup { Place = place, Diameter = diameter, Rows = 2, RowSpacing = gage, Columns = columns, ColumnSpacing = spacing, From = from, At = at };
            if (joint.Seat is { } seat) yield return Flange(SteelBeamHolePlace.BottomFlange, seat.HoleDiameter, seat.Gage.Value, seat.FromColumn - joint.Gap);
            if (joint.Bracket is { } bracket) yield return Flange(SteelBeamHolePlace.BottomFlange, bracket.HoleDiameter, bracket.Gage.Value, bracket.FromColumn - joint.Gap);
            if (joint.FlangePlates is { } plates) yield return Flange(SteelBeamHolePlace.BothFlanges, plates.HoleDiameter, plates.Gage.Value, plates.FromColumn - joint.Gap, plates.Rows, plates.Pitch);
            if (joint.Tab is { } tab)
                yield return new SteelBeamHoleGroup
                {
                    Place = SteelBeamHolePlace.Web, Diameter = tab.HoleDiameter, Rows = tab.Rows.Value, RowSpacing = tab.Pitch, From = from, At = tab.FromColumn - joint.Gap,
                    Top = (tab.Top ?? (beam.Height - tab.Height.Value) / 2) + tab.FirstRow,
                };
            // By the sides of the flange they only go through the two plates.
            if (joint.Over is { } over && over.Gage / 2 < beam.Width / 2)
                foreach (var spacing in new[] { over.Bolts != SteelFrameBolts.Outside ? over.InnerSpacing : null, over.Bolts != SteelFrameBolts.Inside ? over.OuterSpacing : null })
                    if (spacing is double apart) yield return Flange(SteelBeamHolePlace.BottomFlange, over.HoleDiameter, over.Gage.Value, side.Half + over.Overhang - apart / 2, 2, apart);
        }

        // ------------------------------------------------------------------ the columns

        private void Place(SteelFramePlacedSide side, StructuralSectionCatalog catalog)
        {
            var (joint, own, beam) = (side.Joint, side.Own, Beam.Section);
            var isOver = SteelFrameJoints.IsOver(joint.Kind);
            var face = side.IsRight ? SteelColumnFace.Left : SteelColumnFace.Right;
            var stays = own.Arrivals.Select((arrival, at) => (Arrival: arrival, At: at)).Where(one => isOver || one.Arrival.Face != face).ToArray();
            var numbers = stays.Select((one, now) => (one.At, Now: now)).ToDictionary(one => one.At, one => one.Now);
            var arrivals = stays.Select(one => one.Arrival).ToList();
            side.Replaced = own.Arrivals.Count - stays.Length;
            if (!isOver)
            {
                side.Arrival = arrivals.Count;
                arrivals.Add(ArrivalOf(side, face));
            }

            var stiffeners = own.Stiffeners.Where(one => one.Arrival is not int at || numbers.ContainsKey(at)).Select(one => one.Arrival is int at ? one with { Arrival = numbers[at] } : one).ToList();
            side.FirstStiffener = stiffeners.Count;
            if (SteelFrameJoints.IsRigid(joint.Kind) && joint.StiffenerThickness is double thickness && side.Section.TakesStiffeners)
            {
                side.StiffenerHeights = HeightsOf(side).ToArray();
                stiffeners.AddRange(side.StiffenerHeights.Select(at => new SteelColumnStiffener { From = SteelColumnFrom.Bottom, At = at, Thickness = thickness, Clip = Clip }));
            }

            side.FirstGroup = own.HoleGroups.Count;
            // The holes of the end plate, row by row: they are not all as far apart. A plate that goes up more than the column has nothing behind it there.
            var place = side.Section.Room(face).Place;
            var (end, cap) = (EndOf(side), CapOf(side));
            var rows = side.EndPlate?.Rows.Select(down => Top + joint.EndPlate.Above - down).Where(at => at + joint.EndPlate.HoleDiameter / 2 < end - (cap?.Thickness ?? 0) + 1e-6)
                .Select(at => new SteelColumnHoleGroup { Place = place, Diameter = joint.EndPlate.HoleDiameter, Across = 2, Gage = joint.EndPlate.Gage, At = at });
            side.CapHoles = joint.Over == null ? Array.Empty<(double, double)>() : SteelFrameJoints.CapHolesOf(joint.Over);
            side.Parts = SteelColumnParts.Of(new SteelColumn
            {
                Height = end,
                Content = own with { Cap = cap, Arrivals = arrivals, Stiffeners = stiffeners, HoleGroups = own.HoleGroups.Concat(rows ?? Array.Empty<SteelColumnHoleGroup>()).ToArray() },
            }, catalog);
        }

        // The beam of the frame at its column: what the column has for it, when a column has it.
        private SteelColumnArrival ArrivalOf(SteelFramePlacedSide side, SteelColumnFace face)
        {
            var joint = side.Joint;
            var arrival = new SteelColumnArrival { Face = face, From = SteelColumnFrom.Bottom, At = Top, Beam = Beam.Beam.Content, AtRightEnd = side.IsRight };
            if (joint.Angles != null) return arrival with { Kind = SteelColumnArrivalKind.BeamAngles };
            if (joint.EndPlate != null) return arrival with { Kind = SteelColumnArrivalKind.BeamPlate };
            if (joint.Seat is { } seat)
                return arrival with
                {
                    Kind = SteelColumnArrivalKind.Seat,
                    Seat = new SteelColumnSeat
                    {
                        SectionId = seat.SectionId, LongLegUp = seat.LongLegUp, Length = seat.Length.Value, IsBolted = seat.IsBolted, StiffenerThickness = seat.StiffenerThickness, HasTopAngle = seat.HasTopAngle,
                        HoleDiameter = seat.HoleDiameter, Gage = seat.Gage.Value, FromColumn = seat.FromColumn,
                    },
                };
            if (joint.Bracket is { } bracket)
                return arrival with
                {
                    Kind = SteelColumnArrivalKind.Bracket,
                    Bracket = new SteelColumnBracket
                    {
                        Width = bracket.Width.Value, Reach = bracket.Reach, Thickness = bracket.Thickness, Ribs = bracket.Ribs, RibSpacing = bracket.RibSpacing.Value, RibHeight = bracket.RibHeight,
                        RibThickness = bracket.RibThickness, HoleDiameter = bracket.HoleDiameter, Gage = bracket.Gage.Value, FromColumn = bracket.FromColumn,
                    },
                };
            var tab = joint.Tab;
            return arrival with
            {
                Kind = SteelColumnArrivalKind.ShearTab,
                Tab = new SteelColumnTab
                {
                    Width = tab.Width, Height = tab.Height.Value, Thickness = tab.Thickness, Top = tab.Top, HoleDiameter = tab.HoleDiameter, Rows = tab.Rows.Value, Pitch = tab.Pitch, FirstRow = tab.FirstRow,
                    FromColumn = tab.FromColumn,
                },
            };
        }

        // In front of what pushes, under, and of what pulls, over; where the column ends, its cap does the second.
        private IEnumerable<double> HeightsOf(SteelFramePlacedSide side)
        {
            var (joint, beam) = (side.Joint, Beam.Section);
            var bottom = Top - beam.Height;
            yield return joint.FlangePlates is { } under ? bottom - under.Thickness / 2 : joint.EndPlate.Haunch is { } haunch ? bottom - haunch.Tall - side.EndPlate.HaunchPlateTall / 2 : bottom + beam.FlangeThickness / 2;
            if (side.Side.Top.GoesOn) yield return joint.FlangePlates is { } over ? Top + over.Shim + over.Thickness / 2 : Top - beam.FlangeThickness / 2;
        }

        // ------------------------------------------------------------------ the solids

        private static SteelColumnPiece Moved(SteelColumnPiece piece, SteelPoint by) => piece with
        {
            Base = piece.Base.Select(point => point + by).ToArray(), Drills = piece.Drills.Select(drill => drill with { Middle = drill.Middle + by }).ToArray(),
        };

        private IReadOnlyList<SteelColumnPiece> PiecesOf(SteelFramePlacedSide side, ref int bodies)
        {
            var pieces = side.Parts.Pieces.Where(piece => piece.Kind != SteelColumnPieceKind.Beam && !(piece.Kind == SteelColumnPieceKind.Cap && side.IsCapOfFrame)).ToList();
            var body = pieces.Max(piece => piece.Body);
            pieces.AddRange(ExtrasOf(side, () => ++body));
            var before = bodies;
            bodies += body;
            return pieces.Select(piece => Moved(piece, new SteelPoint(side.Axis, 0, 0)) with { Body = piece.Body + before }).ToArray();
        }

        private static readonly SteelPoint Up = new SteelPoint(0, 1, 0);

        private static SteelColumnDrill Down(double x, double y, double z, double diameter, double depth) => new SteelColumnDrill(new SteelPoint(x, y, z), Up, diameter, diameter, depth);

        internal static SteelColumnPiece Box(SteelColumnPieceKind kind, int of, int body, double x0, double x1, double y0, double y1, double z0, double z1, IEnumerable<SteelColumnDrill> drills = null) =>
            new SteelColumnPiece(kind, of, body, new[]
            {
                new SteelPoint(Math.Min(x0, x1), y0, z0), new SteelPoint(Math.Max(x0, x1), y0, z0), new SteelPoint(Math.Max(x0, x1), y0, z1), new SteelPoint(Math.Min(x0, x1), y0, z1),
            }, new SteelPoint(0, y1 - y0, 0)) { Drills = drills?.ToArray() ?? Array.Empty<SteelColumnDrill>() };

        // A plate seen from its front.
        private static SteelColumnPiece Standing(SteelColumnPieceKind kind, int of, int body, IEnumerable<(double X, double Y)> outline, double z0, double z1) =>
            new SteelColumnPiece(kind, of, body, outline.Select(point => new SteelPoint(point.X, point.Y, z0)).ToArray(), new SteelPoint(0, 0, z1 - z0));

        /// <summary>What the joint puts on the column that is not of a column alone, with the axis of the column at zero.</summary>
        private IEnumerable<SteelColumnPiece> ExtrasOf(SteelFramePlacedSide side, Func<int> next)
        {
            var (joint, beam, of) = (side.Joint, Beam.Section, side.Arrival ?? 0);
            double Out(double from) => side.Towards * (side.Half + from);
            var bottom = Top - beam.Height;
            var (end, start) = (side.Parts.Column.Height, side.Parts.ProfileEnd);
            if (joint.FlangePlates is { } plates)
            {
                var (half, length) = (plates.Width.Value / 2, SteelFrameJoints.LengthOf(plates));
                var holes = Enumerable.Range(0, plates.Rows).SelectMany(row => SteelFrameJoints.Both.Select(across => (Along: plates.FromColumn + row * plates.Pitch, Z: across * plates.Gage.Value / 2))).ToArray();
                IEnumerable<SteelColumnDrill> Drills(double y, Func<double, bool> isIn = null) => holes.Where(hole => isIn?.Invoke(hole.Along) != false).Select(hole => Down(Out(hole.Along), y, hole.Z, plates.HoleDiameter, plates.Thickness));
                yield return Box(SteelColumnPieceKind.Tab, of, next(), Out(0), Out(length), bottom - plates.Thickness, bottom, -half, half, Drills(bottom));
                if (side.IsCapExtended)
                {
                    // One plate: the cap and, from its edge on, the one over the beam.
                    var (cap, body) = (side.Cap, next());
                    var edge = cap.Width / 2 - side.Half;
                    yield return Box(SteelColumnPieceKind.Cap, 0, body, -cap.Width / 2, cap.Width / 2, start, end, -cap.Depth / 2, cap.Depth / 2, Drills(end, along => along < edge));
                    if (length > edge) yield return Box(SteelColumnPieceKind.Cap, 0, body, Out(edge), Out(length), start, end, -half, half, Drills(end, along => along >= edge));
                }
                else yield return Box(SteelColumnPieceKind.Tab, of, next(), Out(0), Out(length), Top + plates.Shim, Top + plates.Shim + plates.Thickness, -half, half, Drills(Top + plates.Shim + plates.Thickness));
            }
            else if (side.IsCapOfFrame)
                yield return Box(SteelColumnPieceKind.Cap, 0, next(), -side.Cap.Width / 2, side.Cap.Width / 2, start, end, -side.Cap.Depth / 2, side.Cap.Depth / 2,
                    side.CapHoles.Select(hole => Down(hole.X, end, hole.Z, joint.Over.HoleDiameter, side.Cap.Thickness)));

            if (joint.Over?.CapGusset is { } gusset)
                foreach (var at in SteelFrameJoints.Both)
                    yield return Standing(SteelColumnPieceKind.Gusset, -1, next(), new[] { (at * side.Half, start), (at * (side.Half + side.CapGussetAlong), start), (at * side.Half, start - gusset.Tall) }, -gusset.Thickness / 2, gusset.Thickness / 2);

            if (joint.Bracket?.HasTopAngle == true)
            {
                var (body, wide) = (next(), Math.Min(SteelColumnParts.TopAngleLeg, beam.FlangeWidth) / 2);
                yield return Box(SteelColumnPieceKind.TopAngle, of, body, Out(0), Out(SteelColumnParts.TopAngleThickness), Top, Top + SteelColumnParts.TopAngleLeg, -wide, wide);
                yield return Box(SteelColumnPieceKind.TopAngle, of, body, Out(SteelColumnParts.TopAngleThickness), Out(SteelColumnParts.TopAngleLeg), Top, Top + SteelColumnParts.TopAngleThickness, -wide, wide);
            }
        }

        private IReadOnlyList<SteelColumnPiece> PiecesOf(ref int bodies)
        {
            var body = bodies;
            var pieces = SteelFrameBeam.PiecesOf(Beam, () => ++body).ToList();
            foreach (var side in Sides)
            {
                var (joint, start) = (side.Joint, side.Tip - Left.Tip);
                if (joint.EndPlate is { } plate)
                {
                    // Against the column: its holes are seen from there.
                    var out_ = new SteelPoint(-side.Towards, 0, 0);
                    Drill(pieces, side, side.EndPlate.Rows.SelectMany(down => SteelFrameJoints.Both.Select(across =>
                        new SteelColumnDrill(new SteelPoint(start, plate.Above - down, across * plate.Gage / 2), out_, plate.HoleDiameter, plate.HoleDiameter, plate.Thickness))));
                }

                if (joint.Over is { Bearing: { } bearing } over)
                    Drill(pieces, side, side.CapHoles.Select(hole => Down(side.Axis - Left.Tip + hole.X, -Beam.Section.Height, hole.Z, over.HoleDiameter, bearing.Thickness)));
                if (joint.FlangePlates is { Shim: > 0 } plates)
                {
                    var half = Math.Min(plates.Width.Value, Beam.Section.Width) / 2;
                    pieces.Add(Box(SteelColumnPieceKind.Shim, side.IsRight ? 1 : 0, ++body, side.Face - Left.Tip + side.Towards * Math.Max(0.75, joint.Gap + 0.25), side.Face - Left.Tip + side.Towards * SteelFrameJoints.LengthOf(plates), 0, plates.Shim, -half, half));
                }
            }

            bodies = body;
            return pieces.Select(piece => Moved(piece, new SteelPoint(Left.Tip, Top, 0))).ToArray();
        }

        private static void Drill(List<SteelColumnPiece> pieces, SteelFramePlacedSide side, IEnumerable<SteelColumnDrill> drills)
        {
            var at = pieces.FindIndex(piece => piece.Kind == SteelColumnPieceKind.Plate && piece.Of == (side.IsRight ? 1 : 0));
            if (at >= 0) pieces[at] = pieces[at] with { Drills = drills.ToArray() };
        }
    }
}
