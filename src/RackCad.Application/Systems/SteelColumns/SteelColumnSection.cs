using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>A rectangle of the section seen from the top: X to the right and Z to the front, with zero in its middle.</summary>
    public sealed record SteelColumnBox(SteelBeamSectionPart Part, double MinX, double MaxX, double MinZ, double MaxZ);

    /// <summary>
    /// What a side of the column has for a plate or a hole: which part of the section is there, how far its surface is from the middle of the column (<see cref="Offset"/>, less than
    /// zero inside of a channel or an angle), the room across it, where the middle of that room is, and how thick it is. A place on it is said by how far out it is from the middle
    /// of the column and how far to the right of it, for somebody who looks at that side from outside.
    /// </summary>
    public sealed record SteelColumnRoom(SteelColumnFace Face, SteelColumnPlace Place, SteelBeamSectionPart Part, double Offset, double Width, double Middle, double Thickness, SteelColumnBox Box)
    {
        internal static (int X, int Z) OutOf(SteelColumnFace face) => face switch { SteelColumnFace.Right => (1, 0), SteelColumnFace.Left => (-1, 0), SteelColumnFace.Front => (0, 1), _ => (0, -1) };

        internal static (int X, int Z) RightOf((int X, int Z) outwards) => (outwards.Z, -outwards.X);

        public (double X, double Z) At(double outwards, double across)
        {
            var out_ = OutOf(Face);
            var right = RightOf(out_);
            return (out_.X * outwards + right.X * across, out_.Z * outwards + right.Z * across);
        }

        /// <summary>It goes between the flanges.</summary>
        public bool IsWeb => Part == SteelBeamSectionPart.Web;

        /// <summary>How far out of it goes what is at its sides: the two flanges by a web, or the other leg inside of the corner of an angle; zero when nothing does.</summary>
        public double Past { get; init; }

        /// <summary>At which end of the room, across it, the other leg of an angle is; zero where it is at none.</summary>
        public int Corner { get; init; }

        /// <summary>What comes to it goes between two flanges; at the back of a channel there is nothing in its way.</summary>
        public bool IsBetweenFlanges => IsWeb && Past > 0;

        /// <summary>«patín derecho», «alma, al frente».</summary>
        public string Name => Part switch
        {
            SteelBeamSectionPart.Flange => "patín " + Side("derecho", "izquierdo", "del frente", "de atrás"),
            SteelBeamSectionPart.Wall => "cara " + Side("derecha", "izquierda", "del frente", "de atrás"),
            SteelBeamSectionPart.Leg => "ala, " + Side("a la derecha", "a la izquierda", "al frente", "atrás"),
            _ => "alma, " + Side("a la derecha", "a la izquierda", "al frente", "atrás"),
        };

        private string Side(string right, string left, string front, string back) => Face switch { SteelColumnFace.Right => right, SteelColumnFace.Left => left, SteelColumnFace.Front => front, _ => back };
    }

    /// <summary>One way of standing a section, with its name.</summary>
    public sealed record SteelColumnPosition(int Rotation, bool Mirrored, string Label);

    /// <summary>
    /// I-88 (ADR-0086): the section of a column as it stands. It is the one of <see cref="SteelBeamSection"/>, with the same measures of the catalog, seen from the top of the column
    /// instead of from the end of a beam. Its flanges and web are rectangles; <see cref="Contour"/> is the real contour.
    /// </summary>
    public sealed class SteelColumnSection
    {
        private readonly SteelBeamSection _section;
        private readonly (int X, int Z) _first; // to where the first flange is
        private readonly (int X, int Z) _open; // to where a channel opens

        private SteelColumnSection(SteelBeamSection section)
        {
            _section = section;
            (int, int) To(double across, double up) => Seen(section.Place(across, up)) is var point ? (Math.Sign(Math.Round(point.X, 6)), Math.Sign(Math.Round(point.Y, 6))) : default;
            (_first, _open) = (To(0, 1), To(1, 0));
            Boxes = section.Boxes.Select(box =>
            {
                var (one, other) = (Seen(new Point2D(box.MinZ, box.MinY)), Seen(new Point2D(box.MaxZ, box.MaxY)));
                return new SteelColumnBox(box.Part, Math.Min(one.X, other.X), Math.Max(one.X, other.X), Math.Min(one.Y, other.Y), Math.Max(one.Y, other.Y));
            }).ToArray();
            Rooms = Enum.GetValues<SteelColumnFace>().Select(RoomAt).ToArray();
        }

        /// <summary>The section of that content, or null when the catalog does not have it or does not give its measures.</summary>
        public static SteelColumnSection Of(SteelColumnContent content, StructuralSectionCatalog catalog) => content == null ? null
            : SteelBeamSection.Of(new SteelBeamContent { SectionId = content.SectionId, Rotation = (content.Rotation + 270) % 360, Mirrored = content.Mirrored }, catalog) is { } section ? new SteelColumnSection(section) : null;

        // From the end of a beam, its front at the right, to the top of a column: what goes down there comes to the front here. X stays, and Y is the Z of the column.
        private Point2D Seen(Point2D point) => new Point2D(point.X, -(point.Y + _section.Height / 2));

        public StructuralSectionDefinition Definition => _section.Definition;

        public string Designation => _section.Designation;

        /// <summary>From one flange to the other, both included; the long leg of an angle.</summary>
        public double Depth => _first.X != 0 ? Width : Deep;

        /// <summary>What a flange measures from edge to edge.</summary>
        public double FlangeWidth => _first.X != 0 ? Deep : Width;

        public double WebThickness => _section.WebThickness;

        public double FlangeThickness => _section.FlangeThickness;

        /// <summary>What it measures from side to side.</summary>
        public double Width => _section.Width;

        /// <summary>What it measures from back to front.</summary>
        public double Deep => _section.Height;

        /// <summary>Its rectangles; the inside of a tube is one of them.</summary>
        public IReadOnlyList<SteelColumnBox> Boxes { get; }

        /// <summary>What each side has, in the order of <see cref="SteelColumnFace"/>.</summary>
        public IReadOnlyList<SteelColumnRoom> Rooms { get; }

        public SteelColumnRoom Room(SteelColumnFace face) => Rooms[(int)face];

        /// <summary>It has a web between two flanges, where a stiffener goes.</summary>
        public bool TakesStiffeners => _section.TakesStiffeners;

        public bool IsTube => Definition.Family == StructuralSectionFamily.HssRectangular;

        public bool IsChannel => Definition.Family == StructuralSectionFamily.Channel;

        public bool IsAngle => Definition.Family == StructuralSectionFamily.Angle;

        /// <summary>Its flanges go past the web at both sides.</summary>
        public bool HasTips => TakesStiffeners && !IsChannel;

        /// <summary>From the face of the web to the edge of the flange.</summary>
        public double Outstand => _section.Outstand;

        /// <summary>From one flange to the other.</summary>
        public double Clear => Depth - 2 * FlangeThickness;

        /// <summary>The sides a place is at; none for the tips of the flanges, which are at none of the four.</summary>
        public IReadOnlyList<SteelColumnRoom> RoomsOf(SteelColumnPlace place) => place switch
        {
            SteelColumnPlace.FirstAndSecond => new[] { RoomOf(SteelColumnPlace.First), RoomOf(SteelColumnPlace.Second) },
            SteelColumnPlace.OpenAndBehind => new[] { RoomOf(SteelColumnPlace.Open), RoomOf(SteelColumnPlace.Behind) },
            SteelColumnPlace.FlangeTips => Array.Empty<SteelColumnRoom>(),
            _ => new[] { RoomOf(place) },
        };

        private SteelColumnRoom RoomOf(SteelColumnPlace place) => Rooms.First(room => room.Place == place);

        /// <summary>The places a group of holes has in this section, each with its name. The web, or a leg, is one plate: its holes are the same from both of its faces.</summary>
        public IReadOnlyList<(SteelColumnPlace Place, string Name)> HolePlaces()
        {
            (SteelColumnPlace, string) Named(SteelColumnPlace place) => (place, Capital(RoomOf(place).Name));
            if (IsAngle) return new[] { Named(SteelColumnPlace.Second), Named(SteelColumnPlace.Behind) };
            var flanges = new[] { Named(SteelColumnPlace.First), Named(SteelColumnPlace.Second), (SteelColumnPlace.FirstAndSecond, PairName(true)) };
            return (IsTube ? flanges.Concat(new[] { Named(SteelColumnPlace.Open), Named(SteelColumnPlace.Behind), (SteelColumnPlace.OpenAndBehind, PairName(false)) })
                : flanges.Append((SteelColumnPlace.Open, "El alma"))).ToArray();
        }

        /// <summary>The places the gussets of the base have in this section.</summary>
        public IReadOnlyList<(SteelColumnPlace Place, string Name)> GussetPlaces()
        {
            var places = new List<(SteelColumnPlace, string)> { (SteelColumnPlace.FirstAndSecond, PairName(true)), (SteelColumnPlace.OpenAndBehind, PairName(false)) };
            if (HasTips) places.Add((SteelColumnPlace.FlangeTips, "Las puntas de los patines"));
            places.AddRange(Rooms.Select(room => (room.Place, "Solo " + (room.Part == SteelBeamSectionPart.Wall ? "la " : "el ") + room.Name)));
            return places;
        }

        private string PairName(bool isFlanges)
        {
            var (one, other) = isFlanges ? (RoomOf(SteelColumnPlace.First), RoomOf(SteelColumnPlace.Second)) : (RoomOf(SteelColumnPlace.Open), RoomOf(SteelColumnPlace.Behind));
            return one.Part switch
            {
                SteelBeamSectionPart.Flange => "Los dos patines",
                SteelBeamSectionPart.Web => "El alma, de los dos lados",
                SteelBeamSectionPart.Wall => one.Face is SteelColumnFace.Right or SteelColumnFace.Left ? "Las caras derecha e izquierda" : "Las caras del frente y de atrás",
                _ => Capital(one.Name) + " y " + other.Name.Substring("ala, ".Length),
            };
        }

        internal static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        /// <summary>The real contours of the section (the outer one first), as X and Z.</summary>
        public IReadOnlyList<IReadOnlyList<Point2D>> Contour() => _section.Contour().Select(contour => (IReadOnlyList<Point2D>)contour.Select(Seen).ToArray()).ToArray();

        /// <summary>The upright lines of the section seen from its front, by their X, or from its right, by their Z.</summary>
        internal IReadOnlyList<SteelBeamEdge> Edges(bool isFromFront) => SteelBeamSection.TopEdges(Boxes.Select(box => isFromFront
            ? new SteelBeamSectionBox(box.Part, box.MinX, box.MinZ, box.MaxX, box.MaxZ) : new SteelBeamSectionBox(box.Part, box.MinZ, box.MinX, box.MaxZ, box.MaxX)));

        private SteelColumnRoom RoomAt(SteelColumnFace face)
        {
            var out_ = SteelColumnRoom.OutOf(face);
            var right = SteelColumnRoom.RightOf(out_);
            double Outer(SteelColumnBox box) => out_.X > 0 ? box.MaxX : out_.X < 0 ? -box.MinX : out_.Z > 0 ? box.MaxZ : -box.MinZ;
            (double From, double To) Across(SteelColumnBox box)
            {
                var (one, other) = (right.X * box.MinX + right.Z * box.MinZ, right.X * box.MaxX + right.Z * box.MaxZ);
                return (Math.Min(one, other), Math.Max(one, other));
            }

            var (past, corner) = (0.0, 0);
            // The pieces that are flat to this side: across it they are wider than thick.
            bool IsFlat(SteelColumnBox box) => out_.X != 0 ? box.MaxX - box.MinX < box.MaxZ - box.MinZ : box.MaxZ - box.MinZ < box.MaxX - box.MinX;
            var place = out_ == _first ? SteelColumnPlace.First : out_ == (-_first.X, -_first.Z) ? SteelColumnPlace.Second : out_ == _open ? SteelColumnPlace.Open : SteelColumnPlace.Behind;
            var isFlange = place is SteelColumnPlace.First or SteelColumnPlace.Second;
            var box = IsTube ? Boxes.Where(one => one.Part == SteelBeamSectionPart.Wall && IsFlat(one)).OrderByDescending(Outer).First()
                : IsAngle ? Boxes.First(IsFlat)
                : isFlange ? Boxes.Where(one => one.Part == SteelBeamSectionPart.Flange).OrderByDescending(Outer).First()
                : Boxes.First(one => one.Part == SteelBeamSectionPart.Web);
            var (from, to) = Across(box);
            if (IsAngle)
            {
                // Inside of the corner, the other leg takes its thickness.
                var leg = Across(Boxes.First(one => !ReferenceEquals(one, box)));
                past = Math.Max(0, Math.Round(Boxes.Max(Outer) - Outer(box), 9));
                if (past > 0) (from, to, corner) = leg.From <= from + 1e-9 ? (leg.To, to, -1) : (from, leg.From, 1);
            }
            else if (!IsTube && !isFlange)
            {
                // The back of a channel is whole; any other face of a web is between the flanges.
                var room = IsChannel && place == SteelColumnPlace.Behind ? Depth : Clear;
                (from, to) = (-room / 2, room / 2);
                past = room == Clear ? Outstand : 0;
            }

            return new SteelColumnRoom(face, place, box.Part, Outer(box), to - from, (from + to) / 2, isFlange ? FlangeThickness : WebThickness, box) { Past = past, Corner = corner };
        }

        /// <summary>The ways of standing that section that are different, as they are named in its family.</summary>
        public static IReadOnlyList<SteelColumnPosition> PositionsOf(StructuralSectionDefinition section, StructuralSectionCatalog catalog)
        {
            switch (section?.Family)
            {
                case StructuralSectionFamily.Channel:
                    return new[]
                    {
                        new SteelColumnPosition(0, false, "Abierto al frente"), new SteelColumnPosition(180, false, "Abierto atrás"), new SteelColumnPosition(90, false, "Abierto a la derecha"),
                        new SteelColumnPosition(270, false, "Abierto a la izquierda"),
                    };
                case StructuralSectionFamily.Angle:
                    // Where its corner is and where its long leg goes are read from the section itself; each way of standing, once.
                    var isEqual = section.Dimensions is AngleSectionDimensions { IsEqualLeg: true };
                    var positions = new List<SteelColumnPosition>();
                    foreach (var mirrored in new[] { false, true })
                        foreach (var rotation in new[] { 0, 90, 180, 270 })
                        {
                            if (Of(new SteelColumnContent { SectionId = section.SectionId.Value, Rotation = rotation, Mirrored = mirrored }, catalog) is not { } one) continue;
                            var label = "Esquina " + (one.Room(SteelColumnFace.Back).Offset > 0 ? "atrás" : "al frente") + ", a la " + (one.Room(SteelColumnFace.Right).Offset > 0 ? "derecha" : "izquierda")
                                + (isEqual ? string.Empty : one.Width > one.Deep ? "; ala larga de lado a lado" : "; ala larga de atrás al frente");
                            if (positions.All(other => other.Label != label)) positions.Add(new SteelColumnPosition(rotation, mirrored, label));
                        }

                    return positions;
                case StructuralSectionFamily.HssRectangular:
                    if (section.Dimensions is HssRectangularSectionDimensions { IsSquare: true }) return new[] { new SteelColumnPosition(0, false, "Una sola: es cuadrado") };
                    return new[] { new SteelColumnPosition(0, false, "Lado largo al frente"), new SteelColumnPosition(90, false, "Lado corto al frente") };
                default:
                    return new[] { new SteelColumnPosition(0, false, "Patines a los lados"), new SteelColumnPosition(90, false, "Patines al frente y atrás") };
            }
        }
    }
}
