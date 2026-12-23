using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>
    /// I-88: the changes of a column that are more than one value: the column the page starts with, the pieces it offers for a section or for a beam, another section, another beam and
    /// one beam less. The measures it offers are the ones of the approved sketch (D-44): a start to be changed, not a calculation of the connection.
    /// </summary>
    public static class SteelColumnEditing
    {
        public const string StartSection = "AISC-W-W12X65";

        public const double StartHeight = 240;

        /// <summary>The beam a new arrival starts with.</summary>
        public const string StartBeam = "AISC-W-W12X26";

        public const string StartAngle = "AISC-L-L6X4X1_2";

        private const double Hole = 0.8125; // for a bolt of 3/4"

        /// <summary>The column the page starts with: its section on its base plate.</summary>
        public static SteelColumn Start(StructuralSectionCatalog catalog)
        {
            var id = catalog == null || catalog.TryGetById(StartSection, out _) ? StartSection : catalog.Enabled.FirstOrDefault()?.SectionId.Value ?? StartSection;
            var content = new SteelColumnContent { SectionId = id };
            return new SteelColumn { Height = StartHeight, Content = content with { Base = BaseFor(SteelColumnSection.Of(content, catalog)) } };
        }

        /// <summary>The grout offered under a base plate.</summary>
        public const double StartGrout = 1.5;

        /// <summary>A base plate 5" past the section all around, with an anchor of 1" in each corner.</summary>
        public static SteelColumnBasePlate BaseFor(SteelColumnSection section) => new SteelColumnBasePlate
        {
            Width = Math.Round((section?.Width ?? 12) + 10), Depth = Math.Round((section?.Deep ?? 12) + 10), Thickness = 1.25, AnchorDiameter = 1, AnchorsAcross = 2, AnchorsDeep = 2, EdgeX = 2.5, EdgeZ = 2.5, Grout = StartGrout,
        };

        /// <summary>The hole for the grout, in front of the section.</summary>
        public static SteelColumnGroutHole GroutHoleFor(SteelColumnSection section) => new SteelColumnGroutHole(2, 0, Math.Ceiling(((section?.Deep ?? 12) / 2 + 1.5) * 2) / 2);

        /// <summary>
        /// The gussets offered for a place: one on each side, up to near the edge of the plate and twice as tall, but not over 12" for it. A column takes as many groups of them as it
        /// needs, each with its own measures (D-46).
        /// </summary>
        public static SteelColumnGusset GussetFor(SteelColumnSection section, SteelColumnBasePlate plate, SteelColumnPlace place = SteelColumnPlace.FirstAndSecond)
        {
            var along = 4.5;
            if (section != null && plate != null)
            {
                double Past(SteelColumnFace face, double offset) => (face is SteelColumnFace.Right or SteelColumnFace.Left ? plate.Width / 2 - Math.Abs(plate.MoveX) : plate.Depth / 2 - Math.Abs(plate.MoveZ)) - Math.Abs(offset);
                var past = place == SteelColumnPlace.FlangeTips ? section.RoomsOf(SteelColumnPlace.OpenAndBehind).Min(room => Past(room.Face, section.FlangeWidth / 2)) : section.RoomsOf(place).Min(room => Past(room.Face, room.Offset));
                along = Math.Max(2, Math.Floor(past * 2 + 1e-9) / 2);
            }

            return new SteelColumnGusset { Place = place, Count = 1, Spacing = 4, Thickness = 0.5, Along = along, Tall = Math.Max(along, Math.Min(2 * along, 12)), Clip = 0.75 };
        }

        /// <summary>The ones offered under a cap: up to near its edge, and as tall as they are long, but not under 6".</summary>
        public static SteelColumnGusset GussetFor(SteelColumnSection section, SteelColumnCap cap, SteelColumnPlace place = SteelColumnPlace.FirstAndSecond) =>
            GussetFor(section, cap == null ? null : new SteelColumnBasePlate { Width = cap.Width, Depth = cap.Depth, MoveX = cap.MoveX, MoveZ = cap.MoveZ }, place) is var offered
                ? offered with { IsAtTop = true, Tall = Math.Max(6, offered.Along), Clip = Math.Min(0.75, Math.Round(offered.Along / 4 * 8) / 8) } : null;

        /// <summary>The ones offered for that place, on the base plate or under the cap.</summary>
        public static SteelColumnGusset GussetFor(SteelColumnContent content, SteelColumnSection section, SteelColumnPlace place, bool isAtTop) => isAtTop ? GussetFor(section, content.Cap, place) : GussetFor(section, content.Base, place);

        /// <summary>The next group of gussets of the base: in the first place where there is none yet, so it is not over the ones there are.</summary>
        public static SteelColumnGusset NewGusset(SteelColumnContent content, SteelColumnSection section)
        {
            var taken = (section == null ? Array.Empty<SteelColumnPlace>() : content.Gussets.Where(one => !one.IsAtTop).SelectMany(one => one.Place == SteelColumnPlace.FlangeTips ? new[] { one.Place } : section.RoomsOf(one.Place).Select(room => room.Place)).ToArray()).ToHashSet();
            bool IsFree(SteelColumnPlace place) => place == SteelColumnPlace.FlangeTips ? !taken.Contains(place) : section.RoomsOf(place).All(room => !taken.Contains(room.Place));
            var free = section?.GussetPlaces().Select(place => (SteelColumnPlace?)place.Place).FirstOrDefault(place => IsFree(place.Value));
            return GussetFor(section, content.Base, free ?? SteelColumnPlace.FirstAndSecond);
        }

        /// <summary>A cap for that section: with its holes between the flanges of a W, or out of any other, whose inside has no room for a nut.</summary>
        public static SteelColumnCap CapFor(SteelColumnSection section)
        {
            var (width, deep) = (section?.Width ?? 12, section?.Deep ?? 12);
            if (section?.HasTips == false)
                return new SteelColumnCap { Width = Math.Round(width + 6), Depth = Math.Max(7, Math.Round(deep + 2)), Thickness = 0.75, Holes = new SteelColumnCapHoles(Hole, 2, 2, Math.Round(width + 6) - 3, 3.5) };
            var isAcross = section == null || section.Room(SteelColumnFace.Right).Part == SteelBeamSectionPart.Flange; // its depth goes from side to side
            var along = section == null ? 4 : Math.Max(1, Math.Min(4, Math.Floor(section.Clear - 2 * (Hole / 2 + SteelBeamRules.NutRoom))));
            return new SteelColumnCap { Width = Math.Round(width + 2), Depth = Math.Round(deep + 2), Thickness = 0.75, Holes = isAcross ? new SteelColumnCapHoles(Hole, 2, 2, along, 3.5) : new SteelColumnCapHoles(Hole, 2, 2, 3.5, along) };
        }

        // ------------------------------------------------------------------ the beams that arrive

        /// <summary>A beam that is only a section of the catalog.</summary>
        public static SteelBeamContent BeamOf(string sectionId) => new SteelBeamContent { SectionId = sectionId };

        internal static SteelBeamParts PartsOf(SteelBeamContent beam, StructuralSectionCatalog catalog) => SteelBeamParts.Of(new SteelBeam { Length = SteelBeamEditing.StartLength, Content = beam }, catalog);

        /// <summary>What the column has for a beam that arrives like that: the holes of its plate or of its angles, or a seat when its end has nothing.</summary>
        public static SteelColumnArrivalKind KindFor(SteelBeamContent beam, bool atRightEnd, StructuralSectionCatalog catalog)
        {
            var parts = PartsOf(beam, catalog);
            return parts?.PlateAt(atRightEnd)?.Kind == SteelBeamEndKind.EndPlate ? SteelColumnArrivalKind.BeamPlate : parts?.AnglesAt(atRightEnd).Any() == true ? SteelColumnArrivalKind.BeamAngles : SteelColumnArrivalKind.Seat;
        }

        /// <summary>The same beam received in another way, with the piece offered for it.</summary>
        public static SteelColumnArrival WithKind(SteelColumnArrival arrival, SteelColumnArrivalKind kind, StructuralSectionCatalog catalog)
        {
            var beam = PartsOf(arrival.Beam, catalog)?.Section;
            return arrival with
            {
                Kind = kind,
                Seat = kind == SteelColumnArrivalKind.Seat ? SeatFor(beam) : null,
                Tab = kind is SteelColumnArrivalKind.ShearTab or SteelColumnArrivalKind.FlangePlates ? TabFor(beam) : null,
                Bracket = kind == SteelColumnArrivalKind.Bracket ? BracketFor(beam) : null,
                FlangePlates = kind == SteelColumnArrivalKind.FlangePlates ? FlangePlatesFor(beam) : null,
            };
        }

        /// <summary>
        /// Another beam in the same place. With a plate or angles at its end, the column has their holes; else, it is received as the one before was, with the piece offered for it unless
        /// that piece was changed.
        /// </summary>
        public static SteelColumnArrival WithBeam(SteelColumnArrival arrival, SteelBeamContent beam, SteelBeamTemplate template, StructuralSectionCatalog catalog)
        {
            var changed = arrival with { Beam = beam, BeamTemplateId = template?.Id, BeamTemplateName = template?.Name };
            var kind = KindFor(beam, arrival.AtRightEnd, catalog);
            if (kind == SteelColumnArrivalKind.Seat && arrival.Kind is SteelColumnArrivalKind.ShearTab or SteelColumnArrivalKind.Bracket or SteelColumnArrivalKind.FlangePlates) kind = arrival.Kind;
            var isOwn = arrival.Beam != null && kind == arrival.Kind && !arrival.Equals(WithKind(arrival, kind, catalog));
            return isOwn ? changed : WithKind(changed, kind, catalog);
        }

        /// <summary>The same beam turned around: it arrives with its other end.</summary>
        public static SteelColumnArrival WithEnd(SteelColumnArrival arrival, bool atRightEnd, StructuralSectionCatalog catalog) => Kept(arrival, arrival with { AtRightEnd = atRightEnd }, catalog);

        /// <summary>The beam as its template has it now; the column kept a copy of when it was chosen.</summary>
        public static SteelColumnArrival WithNewest(SteelColumnArrival arrival, SteelBeamTemplate template, StructuralSectionCatalog catalog) =>
            Kept(arrival, arrival with { Beam = template.Content, BeamTemplateId = template.Id, BeamTemplateName = template.Name }, catalog);

        // What was offered for an end is what is offered for the other one; another way of receiving it, or a piece with a measure of its own, was chosen: it stays.
        private static SteelColumnArrival Kept(SteelColumnArrival before, SteelColumnArrival arrival, StructuralSectionCatalog catalog)
        {
            var isOfEnd = before.Kind is SteelColumnArrivalKind.BeamPlate or SteelColumnArrivalKind.BeamAngles;
            var isOffered = before.Kind == KindFor(before.Beam, before.AtRightEnd, catalog) && before.Equals(WithKind(before, before.Kind, catalog));
            return isOfEnd || isOffered ? WithKind(arrival, KindFor(arrival.Beam, arrival.AtRightEnd, catalog), catalog) : arrival;
        }

        /// <summary>The ways of receiving that beam: the four of the column, and the holes of what its end has.</summary>
        public static IReadOnlyList<SteelColumnArrivalKind> KindsFor(SteelColumnArrival arrival, StructuralSectionCatalog catalog) =>
            new[] { SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.ShearTab, SteelColumnArrivalKind.Bracket, SteelColumnArrivalKind.FlangePlates }.Append(KindFor(arrival.Beam, arrival.AtRightEnd, catalog)).Append(arrival.Kind).Distinct().ToArray();

        /// <summary>The beam the page adds: on a seat, at the right, halfway up.</summary>
        public static SteelColumnArrival NewArrival(double height, StructuralSectionCatalog catalog)
        {
            var id = catalog == null || catalog.TryGetById(StartBeam, out _) ? StartBeam : catalog.Enabled.FirstOrDefault()?.SectionId.Value ?? StartBeam;
            return WithBeam(new SteelColumnArrival { Face = SteelColumnFace.Right, At = Math.Round(height / 2) }, BeamOf(id), null, catalog);
        }

        // The usual gage of the bolts of a flange.
        internal static double GageOf(SteelBeamSection beam) => beam == null || beam.Width >= 5 ? 3.5 : beam.Width >= 3.5 ? 2.25 : 1.5;

        private static double WideFor(SteelBeamSection beam) => Math.Max(6, Math.Ceiling((beam?.Width ?? 6.5) + 1.5));

        public static SteelColumnSeat SeatFor(SteelBeamSection beam) => new SteelColumnSeat
        {
            SectionId = StartAngle, LongLegUp = true, Length = WideFor(beam), HasTopAngle = true, HoleDiameter = Hole, Gage = GageOf(beam), FromColumn = 2.5,
        };

        public static SteelColumnTab TabFor(SteelBeamSection beam)
        {
            // As many rows as go between its flanges or, in a beam that lies down, in the one it is against.
            var room = beam == null ? 11.4 : beam.TakesStiffeners && !beam.IsUpright ? beam.Height + 2 : beam.Clear;
            var rows = Math.Max(2, Math.Min(7, 1 + (int)Math.Floor((room - 5) / 3)));
            return new SteelColumnTab { Width = 4.5, Height = 3 * rows, Thickness = 0.375, HoleDiameter = Hole, Rows = rows, Pitch = 3, FirstRow = 1.5, FromColumn = 3 };
        }

        public static SteelColumnBracket BracketFor(SteelBeamSection beam) => new SteelColumnBracket
        {
            Width = WideFor(beam), Reach = 10, Thickness = 0.5, Ribs = 2, RibSpacing = WideFor(beam) - 1.5, RibHeight = 9, RibThickness = 0.5, HoleDiameter = Hole, Gage = GageOf(beam), FromColumn = 6,
        };

        /// <summary>As wide as the beam and a little more, for three rows of bolts, with 1/4" over it so the beam goes in.</summary>
        public static SteelColumnFlangePlates FlangePlatesFor(SteelBeamSection beam) => new SteelColumnFlangePlates
        {
            Width = Math.Max(4, Math.Ceiling(((beam?.Width ?? 6.5) + 0.5) * 2 - 1e-6) / 2), Reach = 10, Thickness = 0.625, Shim = 0.25, HoleDiameter = Hole, Rows = 3, Pitch = 3, Gage = GageOf(beam), FromColumn = 2.5,
        };

        /// <summary>The column without one of its beams: the stiffeners in front of it go too, and the others go on after the one they follow.</summary>
        public static SteelColumnContent WithoutArrival(SteelColumnContent content, int index) => content with
        {
            Arrivals = content.Arrivals.Where((_, at) => at != index).ToArray(),
            Stiffeners = content.Stiffeners.Where(one => one.Arrival != index).Select(one => one.Arrival > index ? one with { Arrival = one.Arrival - 1 } : one).ToArray(),
        };

        // ------------------------------------------------------------------ stiffeners and holes

        /// <summary>The stiffeners the page adds: in front of the last beam that has none, or halfway up.</summary>
        public static SteelColumnStiffener NewStiffener(SteelColumn column)
        {
            var free = Enumerable.Range(0, column.Content.Arrivals.Count).Where(at => column.Content.Stiffeners.All(one => one.Arrival != at)).Select(at => (int?)at).LastOrDefault();
            return new SteelColumnStiffener { Arrival = free, At = Math.Round(column.Height / 2), Thickness = 0.5, Clip = 0.75 };
        }

        /// <summary>The holes the page adds: two side by side where there is room for them, or one, 24" up, in the web or in the first side of a section without one.</summary>
        public static SteelColumnHoleGroup NewHoleGroup(SteelColumnSection section)
        {
            var place = section == null || section.TakesStiffeners ? SteelColumnPlace.Open : section.HolePlaces()[0].Place;
            return new SteelColumnHoleGroup { Place = place, Diameter = Hole, Across = GageRoomOf(section, place) >= 1 ? 2 : 1, Rows = 1, Gage = GageFor(section, place), Pitch = 3, At = 24, Every = 24 };
        }

        /// <summary>What leaves 1 1/4" to each edge there, and in an angle the room for the nut by its other leg, to the half inch, and never over 5 1/2".</summary>
        public static double GageFor(SteelColumnSection section, SteelColumnPlace place) => Math.Max(1, Math.Min(5.5, Math.Floor(GageRoomOf(section, place) * 2 + 1e-9) / 2));

        private static double GageRoomOf(SteelColumnSection section, SteelColumnPlace place) => section?.RoomsOf(place).FirstOrDefault() is not { } room ? 3.5
            : room.Width - 2 * Math.Max(1.25, section.IsAngle ? section.WebThickness + Hole / 2 + SteelBeamRules.NutRoom : 0);

        // ------------------------------------------------------------------ another section

        /// <summary>
        /// The same with another section. A plate, or a group of gussets, that was the one offered for the section before is the one offered for this one; any other stays as it is. What
        /// was in a part this section does not have goes to its first one.
        /// </summary>
        public static SteelColumnContent WithSection(SteelColumnContent content, string sectionId, StructuralSectionCatalog catalog)
        {
            var before = SteelColumnSection.Of(content, catalog);
            var changed = content with { SectionId = sectionId };
            var after = SteelColumnSection.Of(changed, catalog);
            if (after == null) return changed;
            if (!SteelColumnSection.PositionsOf(after.Definition, catalog).Any(one => one.Rotation == changed.Rotation && one.Mirrored == changed.Mirrored))
            {
                changed = changed with { Rotation = 0, Mirrored = false };
                after = SteelColumnSection.Of(changed, catalog);
            }

            return Fitted(changed, content, before, after);
        }

        /// <summary>The same standing in another way: what is offered for a side goes with it.</summary>
        public static SteelColumnContent WithPosition(SteelColumnContent content, int rotation, bool mirrored, StructuralSectionCatalog catalog)
        {
            var changed = content with { Rotation = rotation, Mirrored = mirrored };
            return SteelColumnSection.Of(changed, catalog) is { } after ? Fitted(changed, content, SteelColumnSection.Of(content, catalog), after) : changed;
        }

        // Whether its anchors are drawn, its grout and the hole offered for it say nothing of the plate: it is still the one offered, and it keeps them (D-68).
        private static SteelColumnBasePlate Fitted(SteelColumnBasePlate had, SteelColumnSection before, SteelColumnSection after)
        {
            if (had == null || (had.GroutHole != null && !had.GroutHole.Equals(GroutHoleFor(before)))) return had;
            var (offered, own) = (BaseFor(before), BaseFor(after));
            return had.Equals(offered with { AnchorsDrawn = had.AnchorsDrawn, Grout = had.Grout, GroutHole = had.GroutHole })
                ? own with { AnchorsDrawn = had.AnchorsDrawn, Grout = had.Grout, GroutHole = had.GroutHole == null ? null : GroutHoleFor(after) } : had;
        }

        private static SteelColumnContent Fitted(SteelColumnContent changed, SteelColumnContent content, SteelColumnSection before, SteelColumnSection after)
        {
            var plate = before == null ? content.Base : Fitted(content.Base, before, after);
            var cap = before != null && content.Cap != null && content.Cap.Equals(CapFor(before)) ? CapFor(after) : content.Cap;
            var (gussets, holes) = (after.GussetPlaces().Select(place => place.Place).ToHashSet(), after.HolePlaces().Select(place => place.Place).ToArray());
            return changed with
            {
                Base = plate,
                Cap = cap,
                Gussets = content.Gussets.Select(one =>
                {
                    var place = gussets.Contains(one.Place) ? one.Place : SteelColumnPlace.FirstAndSecond;
                    return before != null && one.Equals(GussetFor(content, before, one.Place, one.IsAtTop)) ? GussetFor(content with { Base = plate, Cap = cap }, after, place, one.IsAtTop) : one with { Place = place };
                }).ToArray(),
                HoleGroups = content.HoleGroups.Select(one => holes.Contains(one.Place) ? one : one with { Place = holes[0] }).ToArray(),
            };
        }
    }
}
