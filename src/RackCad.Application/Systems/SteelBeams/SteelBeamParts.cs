using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>A box in the coordinates of the beam.</summary>
    public sealed record SteelBeamBox(double MinX, double MaxX, double MinY, double MaxY, double MinZ, double MaxZ);

    /// <summary>A hole in its place, with its number: row by row from the edge, and in each row from the back to the front.</summary>
    public sealed record SteelBeamPlacedHole(int Number, double X, double Y, double Z);

    /// <summary>The plate of an end in its place.</summary>
    public sealed record SteelBeamPlacedPlate(bool IsRight, SteelBeamEndKind Kind, SteelBeamPlate Plate, SteelBeamBox Box, IReadOnlyList<SteelBeamPlacedHole> Holes);

    /// <summary>
    /// A connection angle in its place. Its outline is seen from the top (X, and Z as Y): the heel first, then along the leg of the web, whose holes are at <see cref="WebHoleX"/>
    /// (null when it is welded), and last the leg of the other piece, whose holes are at <see cref="OtherHoleZ"/>. Both legs have a hole at every one of <see cref="Rows"/>.
    /// </summary>
    public sealed record SteelBeamPlacedAngle(bool IsRight, bool IsFront, IReadOnlyList<Point2D> Outline, double MinY, double MaxY, double Thickness, double WebLeg, double OtherLeg,
        IReadOnlyList<double> Rows, double? WebHoleX, double OtherHoleZ);

    /// <summary>
    /// One stiffener in its place: the group it is of, its middle along the beam, its outline in the cross-section (Z as X, and Y) and its measures. The outline starts at the
    /// corner of the web and the top flange, before the section is turned.
    /// </summary>
    public sealed record SteelBeamPlacedStiffener(int Group, double X, double Thickness, double Width, double Height, IReadOnlyList<Point2D> Outline)
    {
        public double MinX => X - Thickness / 2;

        public double MaxX => X + Thickness / 2;
    }

    /// <summary>One gusset in its place: the group it is of, its triangle seen from the front (X and Y; its first corner is the square one) and what it takes across.</summary>
    public sealed record SteelBeamPlacedGusset(int Group, bool IsRight, bool IsAbove, IReadOnlyList<Point2D> Triangle, double MinZ, double MaxZ);

    /// <summary>The plate that closes the gussets of a group at one place: its outline seen from the front, with its two ends cut against the end plate and the flange, and its width.</summary>
    public sealed record SteelBeamPlacedGussetPlate(int Group, bool IsRight, bool IsAbove, IReadOnlyList<Point2D> Outline, double Length, double Width);

    /// <summary>
    /// A hole of a group in its place, through one piece of the section. <see cref="Middle"/> is its Y when it goes from the back to the front, and its Z when it is
    /// <see cref="IsVertical"/>; <see cref="Across"/> is how far it is from the top of the beam, in the web, or from the middle of a flange (<see cref="SteelBeamSection.MiddleOf"/>).
    /// </summary>
    public sealed record SteelBeamPlacedGroupHole(int Group, bool IsInWeb, bool IsTop, double X, double Middle, bool IsVertical, double Across, double Length, double Height, SteelBeamSectionBox Through)
    {
        public double MinX => X - Length / 2;

        public double MaxX => X + Length / 2;
    }

    /// <summary>
    /// I-88 (ADR-0085 §3): every piece of a beam in its place, worked out once. The views, the BOM, the previews and the notices read it, so none can say another measure. It
    /// places whatever the beam says: <see cref="SteelBeamRules"/> says what is wrong with it. A cope, and the angles of an end, are only of a section that takes them.
    /// </summary>
    public sealed class SteelBeamParts
    {
        private readonly StructuralSectionCatalog _catalog;

        private SteelBeamParts(SteelBeam beam, SteelBeamSection section, StructuralSectionCatalog catalog)
        {
            _catalog = catalog;
            Beam = beam;
            Section = section;
            var content = beam.Content;
            ProfileStart = ShortOf(content.Left);
            ProfileEnd = beam.Length - ShortOf(content.Right);
            Plates = new[] { PlateOf(content.Left, false), PlateOf(content.Right, true) }.Where(plate => plate != null).ToArray();
            Angles = section.TakesCopes ? AnglesOf(content.Left, false).Concat(AnglesOf(content.Right, true)).ToArray() : Array.Empty<SteelBeamPlacedAngle>();
            Stiffeners = section.TakesStiffeners ? content.Stiffeners.SelectMany(StiffenersOf).ToArray() : Array.Empty<SteelBeamPlacedStiffener>();
            Gussets = content.Gussets.SelectMany(GussetsOf).ToArray();
            GussetPlates = content.Gussets.SelectMany(GussetPlatesOf).ToArray();
            GroupHoles = content.HoleGroups.SelectMany(HolesOf).ToArray();
        }

        /// <summary>The pieces of that beam, or null when the catalog does not have its section.</summary>
        public static SteelBeamParts Of(SteelBeam beam, StructuralSectionCatalog catalog) =>
            SteelBeamSection.Of(beam?.Content, catalog) is { } section ? new SteelBeamParts(beam, section, catalog) : null;

        public SteelBeam Beam { get; }

        public SteelBeamSection Section { get; }

        /// <summary>Where the section starts and ends along the beam: an end plate goes before it, and with angles it stays short.</summary>
        public double ProfileStart { get; }

        public double ProfileEnd { get; }

        /// <summary>What the section is cut to.</summary>
        public double CutLength => ProfileEnd - ProfileStart;

        public IReadOnlyList<SteelBeamPlacedPlate> Plates { get; }

        public IReadOnlyList<SteelBeamPlacedAngle> Angles { get; }

        public IReadOnlyList<SteelBeamPlacedStiffener> Stiffeners { get; }

        public IReadOnlyList<SteelBeamPlacedGusset> Gussets { get; }

        public IReadOnlyList<SteelBeamPlacedGussetPlate> GussetPlates { get; }

        public IReadOnlyList<SteelBeamPlacedGroupHole> GroupHoles { get; }

        private IReadOnlyList<(int One, int Other)> _stiffenerClashes;

        /// <summary>The groups of stiffeners with one that is over another of another group (the first one has the lower number).</summary>
        internal IReadOnlyList<(int One, int Other)> StiffenerClashes => _stiffenerClashes ??= StiffenerClashesOf();

        private IReadOnlyList<(int One, int Other)> StiffenerClashesOf()
        {
            var clashes = new HashSet<(int, int)>();
            var ones = Stiffeners.Select(one => (one.Group, one.MinX, one.MaxX, MinZ: one.Outline.Min(point => point.X), MaxZ: one.Outline.Max(point => point.X), MinY: one.Outline.Min(point => point.Y), MaxY: one.Outline.Max(point => point.Y)))
                .OrderBy(one => one.MinX).ToArray();
            for (var one = 0; one < ones.Length; one++)
                for (var other = one + 1; other < ones.Length && ones[other].MinX < ones[one].MaxX - 1e-6; other++)
                {
                    var (a, b) = (ones[one], ones[other]);
                    if (a.Group != b.Group && a.MinZ < b.MaxZ - 1e-6 && b.MinZ < a.MaxZ - 1e-6 && a.MinY < b.MaxY - 1e-6 && b.MinY < a.MaxY - 1e-6) clashes.Add((Math.Min(a.Group, b.Group), Math.Max(a.Group, b.Group)));
                }

            return clashes.OrderBy(pair => pair).ToArray();
        }

        private IReadOnlyList<(int One, int Other)> _groupClashes;

        /// <summary>The groups of holes with one that is over another: of the same group, or of two of them (the first one has the lower number).</summary>
        internal IReadOnlyList<(int One, int Other)> GroupClashes => _groupClashes ??= ClashesOf();

        // By their places along the beam, so each hole is only looked at with the ones by its side.
        private IReadOnlyList<(int One, int Other)> ClashesOf()
        {
            var clashes = new HashSet<(int, int)>();
            foreach (var piece in GroupHoles.GroupBy(hole => hole.Through))
            {
                var holes = piece.OrderBy(hole => hole.MinX).ToArray();
                for (var one = 0; one < holes.Length; one++)
                    for (var other = one + 1; other < holes.Length && holes[other].MinX < holes[one].MaxX - 1e-6; other++)
                    {
                        var (a, b) = (holes[one], holes[other]);
                        var groups = (Math.Min(a.Group, b.Group), Math.Max(a.Group, b.Group));
                        if (clashes.Contains(groups)) continue;
                        // A slotted hole is its middle line with a round end at each tip; a round one is only its middle.
                        var along = Math.Max(0, Math.Abs(a.X - b.X) - (a.Length - a.Height + b.Length - b.Height) / 2);
                        var across = a.Middle - b.Middle;
                        if (Math.Sqrt(along * along + across * across) < (a.Height + b.Height) / 2 - 1e-6) clashes.Add(groups);
                    }
            }

            return clashes.OrderBy(pair => pair).ToArray();
        }

        public SteelBeamEnd EndAt(bool isRight) => isRight ? Beam.Content.Right : Beam.Content.Left;

        public SteelBeamPlacedPlate PlateAt(bool isRight) => Plates.FirstOrDefault(plate => plate.IsRight == isRight);

        public IEnumerable<SteelBeamPlacedAngle> AnglesAt(bool isRight) => Angles.Where(angle => angle.IsRight == isRight);

        /// <summary>What was cut of that end; null when nothing was, or when the section does not take copes.</summary>
        public SteelBeamCope CopeAt(bool isRight, bool isTop) => !Section.TakesCopes ? null : isTop ? EndAt(isRight).TopCope : EndAt(isRight).BottomCope;

        /// <summary>The section of the beam that receives that end; null when it is not said, or the catalog does not have it, or it is a channel, whose flanges are only at one side.</summary>
        public SteelBeamSection ReceiverAt(bool isRight) => Section.TakesCopes && EndAt(isRight).ReceivingSectionId is { } id && SteelBeamSection.Of(new SteelBeamContent { SectionId = id }, _catalog) is { Definition.Family: not StructuralSectionFamily.Channel } receiver ? receiver : null;

        /// <summary>From an outer face of the beam to that X.</summary>
        public double FromFace(bool isRight, double x) => isRight ? Beam.Length - x : x;

        /// <summary>The section as the copes leave it at that X.</summary>
        internal IReadOnlyList<SteelBeamSectionBox> BoxesAt(double x)
        {
            double Cut(bool isTop) => new[] { false, true }.Select(isRight => CopeAt(isRight, isTop) is { } cope && FromFace(isRight, x) < cope.Length ? cope.Depth : 0).Max();
            return Section.BoxesWithout(Cut(true), Cut(false));
        }

        /// <summary>Where the section changes along the beam: its two ends and the end of each cope, in order.</summary>
        internal IReadOnlyList<double> Stretches() => new[] { ProfileStart, ProfileEnd }
            .Concat(new[] { false, true }.SelectMany(isRight => new[] { false, true }.Select(isTop => CopeAt(isRight, isTop) is { } cope ? FromFace(isRight, cope.Length) : ProfileStart)))
            .Where(x => x >= ProfileStart && x <= ProfileEnd).Select(x => Math.Round(x, 6)).Distinct().OrderBy(x => x).ToArray();

        /// <summary>Whether the section covers, seen from the front, what is at that point.</summary>
        internal bool HidesFromFront(double x, double y, double z) =>
            x > ProfileStart && x < ProfileEnd && BoxesAt(x).Any(box => box.Part != SteelBeamSectionPart.Bore && box.MinY < y && y < box.MaxY && box.MaxZ > z + 1e-6);

        /// <summary>The same, seen from the top.</summary>
        internal bool HidesFromTop(double x, double y, double z) =>
            x > ProfileStart && x < ProfileEnd && BoxesAt(x).Any(box => box.Part != SteelBeamSectionPart.Bore && box.MinZ < z && z < box.MaxZ && box.MaxY > y + 1e-6);

        /// <summary>
        /// The outline of the section seen from its front, with its copes and their round corners; clockwise from the top of its left end. Its flanges are lines inside of it.
        /// </summary>
        public IReadOnlyList<Point2D> Silhouette()
        {
            var points = new List<Point2D>();
            points.AddRange(CornerOf(false, true));
            points.AddRange(CornerOf(true, true).Reverse());
            points.AddRange(CornerOf(true, false));
            points.AddRange(CornerOf(false, false).Reverse());
            return points;
        }

        /// <summary>The corner of an end of the outline, from the tip of the section towards its middle.</summary>
        internal IReadOnlyList<Point2D> CornerOf(bool isRight, bool isTop)
        {
            var (tip, edge, inwards) = (isRight ? ProfileEnd : ProfileStart, isTop ? 0.0 : -Section.Height, isTop ? -1 : 1);
            if (CopeAt(isRight, isTop) is not { } cope || cope.Depth <= 0 || FromFace(isRight, tip) >= cope.Length) return new[] { new Point2D(tip, edge) };
            var end = FromFace(isRight, cope.Length);
            var radius = Math.Max(0, Math.Min(Beam.Content.CopeRadius, Math.Min(Math.Abs(end - tip), cope.Depth)));
            var towardsTip = isRight ? 1 : -1;
            var points = new List<Point2D> { new Point2D(tip, edge + inwards * cope.Depth) };
            if (radius > 0)
                for (var at = 0; at <= 8; at++) // the round corner, tangent to both cuts
                {
                    var angle = Math.PI / 2 * at / 8;
                    points.Add(new Point2D(end + towardsTip * radius * (1 - Math.Sin(angle)), edge + inwards * (cope.Depth - radius * (1 - Math.Cos(angle)))));
                }
            else points.Add(new Point2D(end, edge + inwards * cope.Depth));
            points.Add(new Point2D(end, edge));
            return points;
        }

        /// <summary>The middle of each place of a group of stiffeners along the beam.</summary>
        public IReadOnlyList<double> PlacesOf(SteelBeamStiffener stiffener) => Along(stiffener.From, stiffener.At, stiffener.Count, stiffener.Spacing);

        private double[] Along(SteelBeamFrom from, double first, int count, double spacing) => Enumerable.Range(0, Math.Max(0, count)).Select(at => from switch
        {
            SteelBeamFrom.LeftEnd => first + at * spacing,
            SteelBeamFrom.RightEnd => Beam.Length - first - at * spacing,
            _ => Beam.Length / 2 + first + (at - (count - 1) / 2.0) * spacing,
        }).ToArray();

        /// <summary>The width of a stiffener: the one it says, or up to the edge of the flange, to the eighth below.</summary>
        public double WidthOf(SteelBeamStiffener stiffener) => stiffener.Width ?? Math.Floor(Section.Outstand * 8 + 1e-6) / 8;

        /// <summary>The height of a stiffener: the one it says, or from flange to flange.</summary>
        public double HeightOf(SteelBeamStiffener stiffener) => stiffener.Height ?? Math.Round(Section.Clear, 4);

        /// <summary>The largest cut of its corners a stiffener takes: with more there is no plate against the web.</summary>
        public double MostClipOf(SteelBeamStiffener stiffener) => Math.Min(WidthOf(stiffener), HeightOf(stiffener) / 2) * 0.9;

        /// <summary>How much an end plate goes past the beam on that side of its depth; negative when it does not reach.</summary>
        public double PastBeam(SteelBeamPlacedPlate plate, bool isAbove) => isAbove ? plate.Box.MaxY : -Section.Height - plate.Box.MinY;

        /// <summary>How tall a gusset is with its plate, from the flange, along the end plate.</summary>
        public double TallOf(SteelBeamGusset gusset) => gusset.Tall + (gusset.Plate == null ? 0 : gusset.Plate.Thickness * Hypotenuse(gusset) / gusset.Along);

        private static double Hypotenuse(SteelBeamGusset gusset) => Math.Sqrt(gusset.Along * gusset.Along + gusset.Tall * gusset.Tall);

        // How much the section is short of the outer face of that end.
        private double ShortOf(SteelBeamEnd end) => end?.Kind == SteelBeamEndKind.EndPlate ? end.Plate?.Thickness ?? 0 : end?.Kind == SteelBeamEndKind.WebAngles && Section.TakesCopes ? end.Angles?.Setback ?? 0 : 0;

        private SteelBeamPlacedPlate PlateOf(SteelBeamEnd end, bool isRight)
        {
            if (end == null || end.Kind is not (SteelBeamEndKind.EndPlate or SteelBeamEndKind.BearingPlate) || end.Plate == null) return null;
            var plate = end.Plate;
            var middle = plate.Shift == SteelBeamShift.Centered ? 0 : plate.Shift == SteelBeamShift.Front ? plate.ShiftOffset : -plate.ShiftOffset;
            var (minZ, maxZ) = (middle - plate.Width / 2, middle + plate.Width / 2);
            var isEnd = end.Kind == SteelBeamEndKind.EndPlate;
            SteelBeamBox box;
            if (isEnd)
            {
                var top = plate.HeightMode switch
                {
                    SteelBeamPlateHeight.BelowTop => -plate.HeightOffset,
                    SteelBeamPlateHeight.AboveTop => plate.HeightOffset,
                    _ => -(Section.Height - plate.Height) / 2,
                };
                var (one, other) = (FromFace(isRight, 0), FromFace(isRight, plate.Thickness));
                box = new SteelBeamBox(Math.Min(one, other), Math.Max(one, other), top - plate.Height, top, minZ, maxZ);
            }
            else
            {
                var (one, other) = (FromFace(isRight, plate.FromEnd), FromFace(isRight, plate.FromEnd + plate.Height));
                box = new SteelBeamBox(Math.Min(one, other), Math.Max(one, other), -Section.Height - plate.Thickness, -Section.Height, minZ, maxZ);
            }

            var holes = new List<SteelBeamPlacedHole>();
            if (plate.Holes is { } grid)
            {
                var rows = Enumerable.Range(0, Math.Max(0, grid.Rows)).Select(row => grid.FirstRow is double first ? first + row * grid.Pitch : plate.Height / 2 + (row - (grid.Rows - 1) / 2.0) * grid.Pitch).ToList();
                if (isEnd && grid.LowerRow is double lower) rows.Add(plate.Height - lower);
                foreach (var down in rows)
                    for (var column = 0; column < grid.Columns; column++)
                    {
                        var across = middle + (column - (grid.Columns - 1) / 2.0) * grid.Gage;
                        holes.Add(isEnd
                            ? new SteelBeamPlacedHole(holes.Count + 1, (box.MinX + box.MaxX) / 2, box.MaxY - down, across)
                            : new SteelBeamPlacedHole(holes.Count + 1, FromFace(isRight, plate.FromEnd + down), (box.MinY + box.MaxY) / 2, across));
                    }
            }

            return new SteelBeamPlacedPlate(isRight, end.Kind, plate, box, holes);
        }

        private IEnumerable<SteelBeamPlacedAngle> AnglesOf(SteelBeamEnd end, bool isRight)
        {
            if (end?.Kind != SteelBeamEndKind.WebAngles || end.Angles is not { } angles || LegsOf(angles.SectionId) is not { } legs) yield break;
            var (onWeb, other) = angles.LongLegOnWeb ? (legs.Long, legs.Short) : (legs.Short, legs.Long);
            var web = Section.WebBoxes[0];
            var top = angles.Top is double down ? -down : -(Section.Height - angles.Height) / 2;
            var rows = Enumerable.Range(0, Math.Max(0, angles.Rows)).Select(row => top - angles.FirstRow - row * angles.Pitch).ToArray();
            foreach (var isFront in angles.AtBothSides ? new[] { true, false } : new[] { true })
            {
                var (face, out_) = isFront ? (web.MaxZ, 1) : (web.MinZ, -1);
                Point2D At(double along, double away) => new Point2D(FromFace(isRight, along), face + out_ * away);
                yield return new SteelBeamPlacedAngle(isRight, isFront,
                    new[] { At(0, 0), At(onWeb, 0), At(onWeb, legs.Thickness), At(legs.Thickness, legs.Thickness), At(legs.Thickness, other), At(0, other) },
                    top - angles.Height, top, legs.Thickness, onWeb, other, rows, angles.IsBolted ? FromFace(isRight, angles.WebGage) : null, face + out_ * angles.OtherGage);
            }
        }

        /// <summary>The legs and the thickness of an angle of the catalog; null when it is not one.</summary>
        public (double Long, double Short, double Thickness)? LegsOf(string sectionId) =>
            !string.IsNullOrWhiteSpace(sectionId) && _catalog.TryGetById(sectionId, out var section) && section.Dimensions is AngleSectionDimensions { LongLeg: double longLeg, ShortLeg: double shortLeg, Thickness: double thickness }
                ? (longLeg, shortLeg, thickness) : null;

        public string NameOf(string sectionId) => _catalog.TryGetById(sectionId, out var section) ? section.DisplayName : sectionId;

        private IEnumerable<SteelBeamPlacedStiffener> StiffenersOf(SteelBeamStiffener stiffener, int group)
        {
            var (width, height) = (WidthOf(stiffener), HeightOf(stiffener));
            var top = stiffener.Height == null || (stiffener.Against == SteelBeamFlange.Top) != Section.IsTurnedOver ? Section.Clear / 2 : -Section.Clear / 2 + height;
            var clip = Math.Max(0, Math.Min(stiffener.Clip, MostClipOf(stiffener)));
            foreach (var x in PlacesOf(stiffener))
                foreach (var side in Section.SidesOf(stiffener.Sides))
                {
                    var (web, edge, corner) = (Section.WebFace(side), Section.WebFace(side) + side * width, Section.WebFace(side) + side * clip);
                    var outline = clip > 0
                        ? new[] { (corner, top), (edge, top), (edge, top - height), (corner, top - height), (web, top - height + clip), (web, top - clip) }
                        : new[] { (web, top), (edge, top), (edge, top - height), (web, top - height) };
                    yield return new SteelBeamPlacedStiffener(group, x, stiffener.Thickness, width, height, outline.Select(point => Section.Place(point.Item1, point.Item2)).ToArray());
                }
        }

        // The places of a group of gussets: X of its square corner and Y of the flange, and to where each side goes from there.
        private IEnumerable<(bool IsRight, bool IsAbove, double X, double Y, int Inwards, int Outwards)> CornersOf(SteelBeamGusset gusset)
        {
            foreach (var isRight in new[] { false, true })
                foreach (var isAbove in new[] { true, false })
                    if ((gusset.Ends == SteelBeamGussetEnds.Both || isRight == (gusset.Ends == SteelBeamGussetEnds.Right))
                        && (gusset.Place == SteelBeamGussetPlace.Both || isAbove == (gusset.Place == SteelBeamGussetPlace.Above)))
                        yield return (isRight, isAbove, isRight ? ProfileEnd : ProfileStart, isAbove ? 0 : -Section.Height, isRight ? -1 : 1, isAbove ? 1 : -1);
        }

        private IEnumerable<SteelBeamPlacedGusset> GussetsOf(SteelBeamGusset gusset, int group) => CornersOf(gusset).SelectMany(at => Enumerable.Range(0, Math.Max(0, gusset.Count)).Select(one =>
        {
            var z = (one - (gusset.Count - 1) / 2.0) * gusset.Spacing;
            return new SteelBeamPlacedGusset(group, at.IsRight, at.IsAbove, new[] { new Point2D(at.X, at.Y), new Point2D(at.X + at.Inwards * gusset.Along, at.Y), new Point2D(at.X, at.Y + at.Outwards * gusset.Tall) },
                z - gusset.Thickness / 2, z + gusset.Thickness / 2);
        }));

        private IEnumerable<SteelBeamPlacedGussetPlate> GussetPlatesOf(SteelBeamGusset gusset, int group)
        {
            if (gusset.Plate is not { } plate || !(gusset.Along > 0) || !(gusset.Tall > 0)) yield break;
            // Its outer face is parallel to the slope, and is cut where it meets the end plate and the flange.
            var (along, tall) = (gusset.Along + plate.Thickness * Hypotenuse(gusset) / gusset.Tall, TallOf(gusset));
            foreach (var at in CornersOf(gusset))
                yield return new SteelBeamPlacedGussetPlate(group, at.IsRight, at.IsAbove, new[]
                {
                    new Point2D(at.X, at.Y + at.Outwards * gusset.Tall), new Point2D(at.X + at.Inwards * gusset.Along, at.Y), new Point2D(at.X + at.Inwards * along, at.Y), new Point2D(at.X, at.Y + at.Outwards * tall),
                }, Math.Sqrt(along * along + tall * tall), plate.Width ?? Section.Width);
        }

        private IEnumerable<SteelBeamPlacedGroupHole> HolesOf(SteelBeamHoleGroup group, int index)
        {
            var isInWeb = group.Place == SteelBeamHolePlace.Web;
            var through = isInWeb ? Section.WebBoxes.Select(box => (Box: box, IsTop: false)).ToArray()
                : new[] { true, false }.Where(isTop => group.Place == SteelBeamHolePlace.BothFlanges || isTop == (group.Place == SteelBeamHolePlace.TopFlange))
                    .Select(isTop => (Box: Section.FlangeBox(isTop), IsTop: isTop)).Where(one => one.Box != null).ToArray();
            var isVertical = isInWeb != Section.IsUpright;
            var length = group.SlotLength ?? group.Diameter;
            foreach (var place in Along(group.From, group.At, group.Count, group.Every))
                for (var column = 0; column < group.Columns; column++)
                {
                    var step = group.From == SteelBeamFrom.Center ? (column - (group.Columns - 1) / 2.0) * group.ColumnSpacing : (group.From == SteelBeamFrom.RightEnd ? -1 : 1) * column * group.ColumnSpacing;
                    for (var row = 0; row < group.Rows; row++)
                    {
                        var middle = (row - (group.Rows - 1) / 2.0) * group.RowSpacing;
                        var across = !isInWeb ? middle : group.Top is double top ? top + row * group.RowSpacing : Section.Depth / 2 + middle;
                        foreach (var (box, isTop) in through)
                            yield return new SteelBeamPlacedGroupHole(index, isInWeb, isTop, place + step, Section.MiddleOf(isInWeb, across), isVertical, across, length, group.Diameter, box);
                    }
                }
        }
    }
}
