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
    /// <summary>One way of making a joint agree: what it is, in two lines, and the frame as it would be. Nothing of the frame changes until it is applied (D-82).</summary>
    public sealed record SteelFrameFix(string Header, string Text, SteelFrame Frame, bool ChangesColumn, bool ChangesBeam)
    {
        /// <summary>The way it puts on both pieces, when it is one that is chosen from the list.</summary>
        public SteelFrameJointKind? Kind { get; init; }
    }

    /// <summary>
    /// I-88 (ADR-0087, D-82): what RackCad proposes for a joint that does not agree: to give the column what the beam asks for, or the beam what the column does, or another joint to both. It
    /// writes it in the pieces themselves, with the words of their own pages, so they go on being a column and a beam as any other. One that would not agree either, or that a piece could not
    /// have, is not proposed.
    /// </summary>
    public sealed class SteelFrameFixes
    {
        private readonly StructuralSectionCatalog _catalog;
        private readonly SteelFrame _frame;
        private readonly SteelFrameCheck _check;
        private readonly bool _isRight, _isBoth;
        private readonly HashSet<string> _errors;

        private SteelFrameFixes(SteelFrameCheck check, bool isRight, StructuralSectionCatalog catalog)
        {
            (_check, _frame, _isRight, _catalog) = (check, check.Parts.Frame, isRight, catalog);
            _isBoth = check.AreEqual;
            _errors = SteelFrameRules.ErrorsOf(_frame, catalog).ToHashSet();
        }

        private SteelFrameJoint Joint => _check.At(_isRight);

        private SteelFramePlacedSide Side => Joint.Side;

        private IEnumerable<bool> Applied => _isBoth ? new[] { false, true } : new[] { _isRight };

        // ------------------------------------------------------------------ the list

        /// <summary>
        /// The ways of making the joint of that side agree, the one recommended first; none when it agrees already. The last one puts another joint on both pieces: the way of
        /// <paramref name="kind"/>, or the one offered when none was chosen.
        /// </summary>
        public static IReadOnlyList<SteelFrameFix> Of(SteelFrameCheck check, bool isRight, StructuralSectionCatalog catalog, SteelFrameJointKind? kind = null)
        {
            if (check.At(isRight).Fits) return Array.Empty<SteelFrameFix>();
            var fixes = new SteelFrameFixes(check, isRight, catalog);
            return fixes.OfColumn().Concat(fixes.OfBeam()).Append(fixes.OfBoth(kind)).Where(fix => fix != null).ToArray();
        }

        /// <summary>The frame with another joint in both pieces of that side, whether or not they agree now; null when they do not take it.</summary>
        public static SteelFrameFix With(SteelFrameCheck check, bool isRight, SteelFrameJointKind kind, StructuralSectionCatalog catalog) => new SteelFrameFixes(check, isRight, catalog).New(kind);

        /// <summary>The ways of joining those two pieces take, in the order of the list.</summary>
        public static IReadOnlyList<SteelFrameJointKind> KindsFor(SteelFrameCheck check, bool isRight, StructuralSectionCatalog catalog)
        {
            var fixes = new SteelFrameFixes(check, isRight, catalog);
            return SteelFrameJoints.All.Where(kind => fixes.New(kind) != null).ToArray();
        }

        private IEnumerable<SteelFrameFix> OfColumn()
        {
            if (Joint.State is SteelFrameJointState.BeamMissing or SteelFrameJointState.None) yield break;
            if (Joint.State == SteelFrameJointState.StiffenersOff)
            {
                yield return ColumnFix("Mover los atiesadores de la columna", "Quedan frente a donde empuja la viga", Joint.Column, true);
                yield break;
            }

            if (Joint.State == SteelFrameJointState.HolesApart)
            {
                var isLevel = Math.Abs(Joint.Drop) <= SteelFrameHole.Near;
                var isBeside = Joint.Aside <= SteelFrameJoint.Beside;
                var moved = isBeside ? ColumnFix("Mover los barrenos de la columna", isLevel ? "Quedan donde los trae la viga" : "Quedan donde los trae la viga, a su altura", Joint.Column, true)
                    : ColumnFix("Mover la placa de cortante de la columna", "Queda contra el alma de la viga" + (Joint.Pairs.All(pair => pair.Fits) ? string.Empty : ", con los barrenos donde los trae la viga"), Joint.Column, true);
                if (moved != null) yield return moved;
                yield break;
            }

            var header = Joint.State == SteelFrameJointState.ColumnMissing ? "Arreglar la columna" : "Dejar la viga y cambiar la columna";
            var hasStiffeners = Side.Section.TakesStiffeners && !Side.Section.Room(Side.Face).IsWeb;
            switch (Joint.Beam)
            {
                case SteelFrameUnion.Face:
                    var isPlate = Joint.Frame.Beam.PlateAt(_isRight) != null;
                    var where = Side.Section.Room(Side.Face).Part switch { SteelBeamSectionPart.Flange => "su patín", SteelBeamSectionPart.Web => "su alma", SteelBeamSectionPart.Leg => "su ala", _ => "su cara" };
                    yield return ColumnFix(header, "Barrenar " + where + (isPlate ? " igual que la placa de la viga" + (hasStiffeners ? ", y ponerle atiesadores" : string.Empty) : " igual que los ángulos de la viga"), SteelFrameUnion.Face, false);
                    break;
                case SteelFrameUnion.Rest:
                    // An angle does not go out as far as a bracket.
                    foreach (var kind in new[] { SteelColumnArrivalKind.Seat, SteelColumnArrivalKind.Bracket })
                        yield return ColumnFix(header, kind == SteelColumnArrivalKind.Seat ? "Ponerle un ángulo de asiento" : "Ponerle una ménsula", SteelFrameUnion.Rest, false, kind);
                    break;
                case SteelFrameUnion.Flanges:
                    yield return ColumnFix(header, "Ponerle las placas de los patines y la de cortante", SteelFrameUnion.Flanges, false);
                    break;
                case SteelFrameUnion.Web:
                    yield return ColumnFix(header, "Ponerle una placa de cortante", SteelFrameUnion.Web, false);
                    break;
                case SteelFrameUnion.Over:
                    var cap = ColumnFix(header, Side.Side.Column.Cap == null ? "Ponerle una tapa con los barrenos de la viga" : "Cambiar su tapa por una con los barrenos de la viga", SteelFrameUnion.Over, false);
                    yield return cap != null && cap.Frame.Content.SideAt(_isRight).Column.Arrivals.Count < Side.Side.Column.Arrivals.Count ? cap with { Text = cap.Text + ", y quitarle lo que traía para una viga a su lado" } : cap;
                    break;
            }
        }

        private IEnumerable<SteelFrameFix> OfBeam()
        {
            if (Joint.State is SteelFrameJointState.ColumnMissing or SteelFrameJointState.StiffenersOff or SteelFrameJointState.None) yield break;
            if (Joint.State == SteelFrameJointState.HolesApart)
            {
                // Whatever is done to the beam, what holds it stays where it was made to be.
                if (Math.Abs(Joint.Drop) > SteelFrameHole.Near || Joint.Aside > SteelFrameJoint.Beside) yield break;
                var plate = Joint.Frame.Beam.PlateAt(_isRight);
                var moved = BeamFix("Mover los barrenos de la viga", "Quedan donde los trae la columna", plate != null ? MovedEnd() : EndFor(false));
                yield return moved ?? (plate == null ? null : BeamFix("Cambiar la placa de la viga", "Por la que espera la columna", EndFor(plate.Kind == SteelBeamEndKind.BearingPlate)));
                yield break;
            }

            var header = Joint.State == SteelFrameJointState.BeamMissing ? "Arreglar la viga" : "Dejar la columna y cambiar la viga";
            switch (Joint.Column)
            {
                case SteelFrameUnion.Face:
                    var hasHaunch = Joint.Arrival.Kind == SteelColumnArrivalKind.BeamPlate && EndFor(false) is { Gussets.Count: > 0 };
                    yield return BeamFix(header, Joint.Arrival.Kind == SteelColumnArrivalKind.BeamAngles ? "Ponerle ángulos en el alma, con los barrenos de la columna"
                        : hasHaunch ? "Ponerle una placa de extremo con cartabón, con los barrenos de la columna" : "Ponerle una placa de extremo, con los barrenos de la columna", EndFor(false));
                    break;
                case SteelFrameUnion.Rest:
                    yield return BeamFix(header, "Barrenar su patín de abajo igual que " + (Joint.Arrival.Kind == SteelColumnArrivalKind.Seat ? "el asiento" : "la ménsula"), EndFor(false));
                    break;
                case SteelFrameUnion.Flanges:
                    yield return BeamFix(header, "Barrenar sus patines y su alma igual que las placas de la columna", EndFor(false));
                    break;
                case SteelFrameUnion.Web:
                    yield return BeamFix(header, "Barrenar su alma igual que la placa de cortante", EndFor(false));
                    break;
                case SteelFrameUnion.Over:
                    yield return BeamFix(header, "Barrenar su patín de abajo igual que la tapa", EndFor(false));
                    yield return BeamFix(header, "Ponerle una placa de apoyo, con los barrenos de la tapa", EndFor(true));
                    break;
            }
        }

        private SteelFrameFix OfBoth(SteelFrameJointKind? kind)
        {
            // The first one of the list they take, but not the one the beam has already.
            var had = Joint.Beam == SteelFrameUnion.None ? null : SteelFrameJoints.KindOf(Joint);
            var fix = kind is SteelFrameJointKind asked ? New(asked) : SteelFrameJoints.All.Where(one => one != had).Select(New).FirstOrDefault(one => one != null);
            return fix == null ? null : fix with
            {
                Header = Joint.State == SteelFrameJointState.None ? "Ponerles la unión a las dos" : "Poner otra unión en las dos piezas", Text = "La eliges de la lista; RackCad pone en cada pieza lo suyo",
            };
        }

        // ------------------------------------------------------------------ building it

        // The frame as it would be: it can be drawn, the sides that were looked at agree, and the other one is not worse than it was.
        private bool IsGood(SteelFrame frame)
        {
            if (SteelFrameRules.ErrorsOf(frame, _catalog).Any(error => !_errors.Contains(error))) return false;
            var check = new SteelFrameCheck(SteelFrameParts.Of(frame, _catalog));
            return Applied.All(isRight => check.At(isRight).Fits) && (_isBoth || !_check.At(!_isRight).Fits || check.At(!_isRight).Fits);
        }

        private SteelFrameFix ColumnFix(string header, string text, SteelFrameUnion union, bool isMoved, SteelColumnArrivalKind? rest = null)
        {
            var frame = WithColumns(_frame, _check.Parts, union, isMoved, rest);
            return frame == null ? null : new SteelFrameFix(header, text, frame, true, false);
        }

        // The first of those ends that agrees.
        private SteelFrameFix BeamFix(string header, string text, params SteelFrameBeamEnd[] ends)
        {
            foreach (var end in ends.Where(end => end != null))
            {
                var tries = end.Gussets.Count > 0 && _check.Parts.Beam.Section.Height > PartsOf(Joint.Arrival?.Beam)?.Section.Height ? new[] { end, end with { Gussets = Array.Empty<SteelBeamGusset>() } } : new[] { end };
                foreach (var frame in tries.SelectMany(one => WithEnds(_frame, one)))
                {
                    if (IsGood(frame)) return new SteelFrameFix(header, text, frame, false, true);
                    // A beam that is not as deep as the one the column was made for pushes somewhere else.
                    if (SteelFrameParts.Of(frame, _catalog) is { } parts && new SteelFrameCheck(parts).At(_isRight) is { State: SteelFrameJointState.StiffenersOff } joint && WithColumns(frame, parts, joint.Column, true, null) is { } both)
                        return new SteelFrameFix(header, text + ", y mover los atiesadores de la columna", both, true, true);
                }
            }

            return null;
        }

        private SteelFrameFix New(SteelFrameJointKind kind)
        {
            var text = SteelFrameJoints.LabelOf(kind);
            if (SteelFrameJoints.ReceiverOf(kind) is { } receiver)
            {
                // The column first, as its page offers it for this beam; then the holes of the beam in front of the ones it has.
                var first = Each(_frame, (column, side) => WithArrival(column, side, _check.Parts, false, arrival => SteelColumnEditing.WithKind(arrival, receiver, _catalog), kind == SteelFrameJointKind.FlangePlates ? 0.625 : null));
                if (first == null || SteelFrameParts.Of(first, _catalog) is not { } parts) return null;
                var column = new SteelFrameJoint(parts, parts.SideAt(_isRight));
                if (column.Arrival == null || EndOf(column, false) is not { } end) return null;
                var last = WithEnds(first, end).Select(both => WithColumns(both, (one, side, atRightEnd) => WithArrival(one, side, _check.Parts, atRightEnd, arrival => arrival with { Beam = both.Content.Beam, BeamTemplateId = null, BeamTemplateName = null }, null)))
                    .FirstOrDefault(one => one != null);
                return last == null ? null : Both(last);
            }

            var turned = SteelColumnSection.Of(SteelColumnTurns.Turned(WithoutCap(Side.Side.Column), QuartersFor(Side.Side.Column, IsOver(kind))), _catalog);
            if (turned == null || SteelFrameJoints.StartOf(kind, _check.Parts.Beam.Section, turned) is not { } start) return null;
            var frame = WithEnds(_frame, start).Select(beam => SteelFrameParts.Of(beam, _catalog) is { } placed ? WithColumns(beam, placed, IsOver(kind) ? SteelFrameUnion.Over : SteelFrameUnion.Face, false, null) : null).FirstOrDefault(one => one != null);
            return frame == null ? null : Both(frame);

            // One of the two may be as it was: it had already what that joint asks of it.
            SteelFrameFix Both(SteelFrame made) => new SteelFrameFix(text, text, made, Applied.Any(isRight => !made.Content.SideAt(isRight).Column.Equals(_frame.Content.SideAt(isRight).Column)), !made.Content.Beam.Equals(_frame.Content.Beam)) { Kind = kind };
        }

        private static bool IsOver(SteelFrameJointKind kind) => kind is SteelFrameJointKind.OverPlates or SteelFrameJointKind.OverFlange;

        private static SteelColumnContent WithoutCap(SteelColumnContent column) => column with { Cap = null };

        private int QuartersFor(SteelColumnContent column, bool isOver) => SteelFrameParts.QuartersOf(isOver ? WithoutCap(column) : column, isOver, _catalog);

        // ------------------------------------------------------------------ the columns

        private SteelFrame Each(SteelFrame frame, Func<SteelColumnContent, SteelFramePlacedSide, SteelColumnContent> make)
        {
            foreach (var isRight in Applied)
            {
                if (make(frame.Content.SideAt(isRight).Column, _check.Parts.SideAt(isRight)) is not { } column) return null;
                frame = SteelFrameEditing.With(frame, isRight, side => SteelFrameEditing.WithOwnColumn(side, column));
            }

            return frame;
        }

        // The two columns are the same one as long as the beam comes to them as a mirror does; when it does not, the one at the right is made for the right end of the beam.
        private SteelFrame WithColumns(SteelFrame frame, Func<SteelColumnContent, SteelFramePlacedSide, bool, SteelColumnContent> make)
        {
            foreach (var atRightEnd in Applied.Contains(true) ? new[] { false, true } : new[] { false })
                if (Each(frame, (column, side) => make(column, side, atRightEnd && side.IsRight)) is { } changed && IsGood(changed)) return changed;
            return null;
        }

        // With a cap for a beam over it, what the column has for the beams that come across that one stays; unless it does not fit any more in a column that ends under the beam.
        private SteelFrame WithColumns(SteelFrame frame, SteelFrameParts parts, SteelFrameUnion union, bool isMoved, SteelColumnArrivalKind? rest)
        {
            SteelFrame Made(bool isAlone) => WithColumns(frame, (column, side, atRightEnd) => ColumnFor(column, side, parts, union, isMoved, atRightEnd, rest, isAlone));
            return Made(false) ?? (union == SteelFrameUnion.Over ? Made(true) : null);
        }

        // The column with what the beam of that frame asks it for at that side; null when it cannot be told from its holes.
        private SteelColumnContent ColumnFor(SteelColumnContent column, SteelFramePlacedSide side, SteelFrameParts parts, SteelFrameUnion union, bool isMoved, bool atRightEnd, SteelColumnArrivalKind? rest, bool isAlone)
        {
            var (beam, isRight) = (parts.Beam, side.IsRight);
            SteelFrameGrid Grid(SteelFramePlane plane) => SteelFrameGrid.Of(SteelFrameEnds.JointOf(beam, isRight, plane, SteelFrameEnds.MostAtSide).Select(one => one.Place).ToArray());
            const double Room = SteelColumnParts.BeamRoom;
            switch (union)
            {
                case SteelFrameUnion.Face:
                    var isPlate = beam.PlateAt(isRight) != null;
                    return WithArrival(column, side, parts, atRightEnd, arrival => SteelColumnEditing.WithKind(arrival, isPlate ? SteelColumnArrivalKind.BeamPlate : SteelColumnArrivalKind.BeamAngles, _catalog), isPlate && !isMoved ? 0.5 : null);
                case SteelFrameUnion.Rest:
                    if (Grid(SteelFramePlane.Bottom) is not { IsPair: true, Alongs.Count: 1 } two) return null;
                    var from = Round(two.Alongs[0] + Room);
                    return WithArrival(column, side, parts, atRightEnd, arrival =>
                    {
                        var kind = isMoved ? arrival.Kind : rest ?? SteelColumnArrivalKind.Seat;
                        if (kind == SteelColumnArrivalKind.Seat && !isMoved && from > 2.75) return null;
                        var made = isMoved ? arrival : SteelColumnEditing.WithKind(arrival, kind, _catalog);
                        return made.Seat != null ? made with { Seat = made.Seat with { HoleDiameter = two.Diameter, Gage = two.Gage, FromColumn = from, Length = Math.Max(made.Seat.Length, two.Gage + 2.5) } }
                            : made with { Bracket = made.Bracket with { HoleDiameter = two.Diameter, Gage = two.Gage, FromColumn = from, Reach = isMoved ? Math.Max(made.Bracket.Reach, from + 1.5) : Math.Max(8, Math.Ceiling(from + 4 - 1e-9)) } };
                    }, null);
                case SteelFrameUnion.Web:
                    return Grid(SteelFramePlane.Web) is { Alongs.Count: 1, IsEven: true } web
                        ? WithArrival(column, side, parts, atRightEnd, arrival => (isMoved ? arrival : SteelColumnEditing.WithKind(arrival, SteelColumnArrivalKind.ShearTab, _catalog)) is var made ? made with { Tab = TabFor(made.Tab, web, beam, isMoved) } : null, null) : null;
                case SteelFrameUnion.Flanges:
                    if (Grid(SteelFramePlane.Bottom) is not { IsPair: true, IsEven: true } flange || Grid(SteelFramePlane.Web) is not { Alongs.Count: 1, IsEven: true } ofWeb) return null;
                    return WithArrival(column, side, parts, atRightEnd, arrival =>
                    {
                        var made = isMoved ? arrival : SteelColumnEditing.WithKind(arrival, SteelColumnArrivalKind.FlangePlates, _catalog);
                        var (first, pitch) = (Round(flange.Alongs[0] + Room), flange.AlongStep ?? made.FlangePlates.Pitch);
                        var needed = Round(first + (flange.Alongs.Count - 1) * pitch + 1.5);
                        return made with
                        {
                            Tab = TabFor(made.Tab, ofWeb, beam, isMoved),
                            FlangePlates = made.FlangePlates with
                            {
                                HoleDiameter = flange.Diameter, Gage = flange.Gage, Rows = flange.Alongs.Count, Pitch = pitch, FromColumn = first, Width = Math.Max(made.FlangePlates.Width, flange.Gage + 2.5),
                                Reach = isMoved ? Math.Max(made.FlangePlates.Reach, needed) : needed,
                            },
                        };
                    }, isMoved ? null : 0.625);
                case SteelFrameUnion.Over:
                    return CapFor(column, parts, isRight, isMoved, isAlone);
                default:
                    return null;
            }
        }

        private static double Round(double value) => Math.Round(value, 4);

        // A plate for the web with its holes where the ones of the beam are: 1 1/2" to each edge.
        private static SteelColumnTab TabFor(SteelColumnTab had, SteelFrameGrid holes, SteelBeamParts beam, bool isMoved)
        {
            const double Edge = 1.5;
            var (rows, pitch, from) = (holes.Acrosses.Count, holes.AcrossStep ?? had.Pitch, Round(holes.Alongs[0] + SteelColumnParts.BeamRoom));
            var height = Round((rows - 1) * pitch + 2 * Edge);
            if (isMoved) height = Math.Max(height, had.Height);
            var top = Round(holes.Acrosses[0] - (height - (rows - 1) * pitch) / 2);
            return had with
            {
                HoleDiameter = holes.Diameter, Rows = rows, Pitch = pitch, FirstRow = Round((height - (rows - 1) * pitch) / 2), Height = height, FromColumn = from, Width = isMoved ? Math.Max(had.Width, from + Edge) : from + Edge,
                Top = Math.Abs(top - (beam.Section.Height - height) / 2) < 0.01 ? null : top,
            };
        }

        // What the column has for the beam of the frame, in the place it had it or, when it had none, at the side that looks to the beam. The stiffeners that go with it stay, or are put.
        private SteelColumnContent WithArrival(SteelColumnContent column, SteelFramePlacedSide side, SteelFrameParts parts, bool atRightEnd, Func<SteelColumnArrival, SteelColumnArrival> make, double? stiffener)
        {
            var at = SteelFrameParts.ArrivalOf(column);
            var content = parts.Frame.Content;
            var face = QuartersFor(column, false) switch { 0 => SteelColumnFace.Right, 1 => SteelColumnFace.Front, 2 => SteelColumnFace.Left, _ => SteelColumnFace.Back };
            var had = at is int index ? column.Arrivals[index] : new SteelColumnArrival { Face = face, From = SteelColumnFrom.Bottom, At = Round(parts.Top) };
            // The same beam goes on being the one of the template it said, or of none.
            var isSame = had.Beam != null && had.Beam.Equals(content.Beam);
            var made = make(had with
            {
                Beam = content.Beam, AtRightEnd = atRightEnd, BeamTemplateId = isSame ? had.BeamTemplateId : content.IsBeamChanged ? null : content.BeamTemplateId,
                BeamTemplateName = isSame ? had.BeamTemplateName : content.IsBeamChanged ? null : content.BeamTemplateName,
            });
            if (made == null) return null;
            var own = at ?? column.Arrivals.Count;
            var section = SteelColumnSection.Of(column, _catalog);
            var hasNone = column.Stiffeners.All(one => one.Arrival != own);
            // A cap with holes was for a beam over it, that now comes to the side.
            var cap = at == null && column.Cap?.Holes != null && column.Cap.BeamSectionId != null ? column.Cap with { Holes = null, BeamSectionId = null } : column.Cap;
            return column with
            {
                Cap = cap,
                Arrivals = at == null ? column.Arrivals.Append(made).ToArray() : column.Arrivals.Select((one, place) => place == own ? made : one).ToArray(),
                Stiffeners = stiffener is double thickness && hasNone && section.TakesStiffeners && !section.Room(made.Face).IsWeb
                    ? column.Stiffeners.Append(new SteelColumnStiffener { Arrival = own, Thickness = thickness, Clip = Math.Min(0.75, Math.Floor(section.Outstand * 4) / 8) }).ToArray() : column.Stiffeners,
            };
        }

        // A cap with the holes of the beam over it, at least 1 1/2" past them and 1/2" past the column; what it had for that beam at its side goes.
        private SteelColumnContent CapFor(SteelColumnContent column, SteelFrameParts parts, bool isRight, bool isMoved, bool isAlone)
        {
            var beam = parts.Beam;
            var holes = beam.PlateAt(isRight) is { } plate ? plate.Holes.Select(hole => new SteelFrameHole(beam.FromFace(isRight, hole.X), hole.Z, plate.Plate.Holes.Diameter, plate.Plate.Holes.Diameter)).ToArray()
                : SteelFrameEnds.JointOf(beam, isRight, SteelFramePlane.Bottom, SteelFrameEnds.MostOver).Select(one => one.Place).ToArray();
            if (SteelFrameGrid.Of(holes) is not { IsEven: true } grid) return null;
            var isDeep = (column.Cap is { Holes: not null, BeamSectionId: not null } had ? had.BeamRunsDeep ? 1 : 0 : QuartersFor(column, true)) % 2 == 1;
            if (SteelFrameParts.ArrivalOf(column) is int at && (isAlone || SteelFrameParts.IsDeep(column.Arrivals[at].Face) == isDeep)) column = SteelColumnEditing.WithoutArrival(column, at);
            var section = SteelColumnSection.Of(column, _catalog);
            var (along, across) = (grid.Alongs[^1] - grid.Alongs[0], grid.Acrosses[^1] - grid.Acrosses[0]);
            var cap = column.Cap ?? new SteelColumnCap { Thickness = 0.75 };
            double Needed(double span, double own, double before, double move) => Math.Max(before, Math.Max(Math.Ceiling(span + 3 - 1e-9), isMoved ? 0 : Math.Ceiling(own + 1 + 2 * Math.Abs(move) - 1e-9)));
            var (alongStep, acrossStep) = (grid.AlongStep ?? 0, grid.AcrossStep ?? 0);
            return column with
            {
                Cap = cap with
                {
                    Width = Needed(isDeep ? across : along, section.Width, cap.Width, cap.MoveX), Depth = Needed(isDeep ? along : across, section.Deep, cap.Depth, cap.MoveZ),
                    Holes = isDeep ? new SteelColumnCapHoles(grid.Diameter, grid.Acrosses.Count, grid.Alongs.Count, acrossStep, alongStep) : new SteelColumnCapHoles(grid.Diameter, grid.Alongs.Count, grid.Acrosses.Count, alongStep, acrossStep),
                    BeamSectionId = parts.Frame.Content.Beam.SectionId, BeamRunsDeep = isDeep,
                },
            };
        }

        // ------------------------------------------------------------------ the beam

        private SteelBeamParts PartsOf(SteelBeamContent beam) => beam == null ? null : SteelColumnEditing.PartsOf(beam, _catalog);

        // The frame with that at the tips that are looked at, instead of the holes their joints had; and, when that is not the same, also instead of any other hole there where the new ones go.
        private IEnumerable<SteelFrame> WithEnds(SteelFrame frame, SteelFrameBeamEnd end)
        {
            var before = frame.Content.Beam;
            var goes = end.Holes.SelectMany(group => SteelFrameEnds.PlanesOf(group.Place)).Distinct().ToArray();
            var only = With(Array.Empty<SteelFramePlane>());
            if (only == null) yield break;
            yield return frame with { Content = SteelFrameEditing.WithOwnBeam(frame.Content, only) };
            if (goes.Length > 0 && before.HoleGroups.Count > 0 && With(goes) is { } wide && !wide.Equals(only)) yield return frame with { Content = SteelFrameEditing.WithOwnBeam(frame.Content, wide) };

            SteelBeamContent With(IReadOnlyList<SteelFramePlane> also)
            {
                var beam = before;
                foreach (var isRight in Applied)
                {
                    if (SteelBeamParts.Of(new SteelBeam { Length = _check.Parts.Beam.Beam.Length, Content = beam }, _catalog) is not { } parts) return null;
                    beam = SteelFrameEnds.Put(parts, isRight, _check.Parts.SideAt(isRight).IsOver, end, SteelFrameEnds.PlanesOf(_check.At(isRight).Beam).Union(also).ToArray());
                }

                return beam;
            }
        }

        private SteelFrameBeamEnd EndFor(bool hasPlate) => EndOf(Joint, hasPlate);

        // What the beam needs at its tip for what the column has.
        private SteelFrameBeamEnd EndOf(SteelFrameJoint joint, bool hasPlate)
        {
            var (beam, side) = (_check.Parts.Beam.Section, joint.Side);
            if (joint.Column == SteelFrameUnion.Over) return OverEnd(side.Side.Column, hasPlate);
            if (joint.Arrival is not { } arrival) return null;
            var gap = SteelColumnParts.ShortOf(arrival);
            SteelBeamHoleGroup Web(SteelColumnTab tab, SteelBeamSection made) => new SteelBeamHoleGroup
            {
                Place = SteelBeamHolePlace.Web, Diameter = tab.HoleDiameter, Rows = tab.Rows, RowSpacing = tab.Pitch, ColumnSpacing = 3, Every = 24, At = Round(tab.FromColumn - gap),
                Top = (tab.Top ?? ((made?.Height ?? beam.Height) - tab.Height) / 2) + tab.FirstRow is var top && Math.Abs(top + (tab.Rows - 1) * tab.Pitch / 2 - beam.Height / 2) < 0.01 ? null : Round(top),
            };
            var ofArrival = PartsOf(arrival.Beam);
            switch (arrival.Kind)
            {
                case SteelColumnArrivalKind.BeamPlate or SteelColumnArrivalKind.BeamAngles:
                    return ofArrival == null ? null : Fitted(SteelFrameEnds.Take(ofArrival, arrival.AtRightEnd, false), ofArrival, arrival.AtRightEnd != side.IsRight);
                case SteelColumnArrivalKind.Seat:
                    return Bottom(arrival.Seat.HoleDiameter, arrival.Seat.Gage, arrival.Seat.FromColumn);
                case SteelColumnArrivalKind.Bracket:
                    return Bottom(arrival.Bracket.HoleDiameter, arrival.Bracket.Gage, arrival.Bracket.FromColumn);
                case SteelColumnArrivalKind.ShearTab:
                    return new SteelFrameBeamEnd(SteelBeamEnd.Nothing) { Holes = new[] { Web(arrival.Tab, ofArrival?.Section) } };
                default:
                    var plates = arrival.FlangePlates;
                    var flanges = SteelFrameJoints.FlangeGroup(plates.HoleDiameter, 2, plates.Gage, plates.Rows, plates.Pitch, Round(plates.FromColumn - gap)) with { Place = SteelBeamHolePlace.BothFlanges };
                    return new SteelFrameBeamEnd(SteelBeamEnd.Nothing) { Holes = new[] { flanges, Web(arrival.Tab, ofArrival?.Section) } };
            }

            SteelFrameBeamEnd Bottom(double hole, double gage, double from) => from - gap <= 0 ? null : new SteelFrameBeamEnd(SteelBeamEnd.Nothing) { Holes = new[] { SteelFrameJoints.FlangeGroup(hole, 2, gage, 1, 3, Round(from - gap)) } };
        }

        // The end of another beam on this one, as high from its top; seen from the other side when the column is the one at the right and was made for the left end.
        private SteelFrameBeamEnd Fitted(SteelFrameBeamEnd end, SteelBeamParts of, bool isMirrored)
        {
            var isSame = Math.Abs(of.Section.Height - _check.Parts.Beam.Section.Height) < 1e-6;
            var was = of.Plates.FirstOrDefault(plate => ReferenceEquals(plate.Plate, end.End.Plate));
            if (end.End.Plate is { } plate && was != null)
            {
                if (!isSame) plate = plate with { HeightMode = was.Box.MaxY > 0 ? SteelBeamPlateHeight.AboveTop : SteelBeamPlateHeight.BelowTop, HeightOffset = Round(Math.Abs(was.Box.MaxY)) };
                if (isMirrored && plate.Shift != SteelBeamShift.Centered) plate = plate with { Shift = plate.Shift == SteelBeamShift.Front ? SteelBeamShift.Back : SteelBeamShift.Front };
                return end with { End = end.End with { Plate = plate } };
            }

            return end.End.Angles is { } angles && !isSame ? end with { End = end.End with { Angles = angles with { Top = Round(angles.Top ?? (of.Section.Height - angles.Height) / 2) } } } : end;
        }

        // For the holes of a cap: through the bottom flange, when they are under it, or through a plate as large as the cap.
        private SteelFrameBeamEnd OverEnd(SteelColumnContent column, bool hasPlate)
        {
            if (column.Cap is not { Holes: not null }) return null;
            var turned = SteelColumnTurns.Turned(column, SteelFrameParts.QuartersOf(column, true, _catalog));
            var (cap, section, beam) = (turned.Cap, SteelColumnSection.Of(turned, _catalog), _check.Parts.Beam.Section);
            var (holes, move) = (cap.Holes, cap.MoveX);
            var reach = (holes.Across - 1) * holes.SpacingX / 2;
            var middle = Math.Max(reach + 1.5, section.Width / 2 + SteelFrameEditing.StartOverhang + move);
            var stiffeners = SteelFrameJoints.StiffenersOver(beam, section, middle - move);
            if (hasPlate)
                return new SteelFrameBeamEnd(new SteelBeamEnd(SteelBeamEndKind.BearingPlate, SteelFrameJoints.BearingOf(holes.Diameter, holes.Across, holes.SpacingX, holes.Deep, holes.SpacingZ, cap.Width, cap.Depth, Math.Max(middle, cap.Width / 2)))) { Stiffeners = stiffeners };
            // 1 1/4" to the edge of the flange, more or less.
            if ((holes.Deep - 1) * holes.SpacingZ / 2 > beam.FlangeWidth / 2 - 1.2) return null;
            return new SteelFrameBeamEnd(SteelBeamEnd.Nothing) { Holes = new[] { SteelFrameJoints.FlangeGroup(holes.Diameter, holes.Deep, holes.SpacingZ, holes.Across, holes.SpacingX, Round(middle - reach)) }, Stiffeners = stiffeners };
        }

        // The tip as it is, with its holes where the ones of the column are; null when its plate does not take them there.
        private SteelFrameBeamEnd MovedEnd()
        {
            var parts = _check.Parts.Beam;
            var end = SteelFrameEnds.Take(parts, _isRight, Side.IsOver);
            if (parts.PlateAt(_isRight) is not { } plate) return null;
            if (SteelFrameGrid.Of(Joint.Pairs[0].Column) is not { } grid) return null;
            const double Edge = 1;
            if (plate.Kind == SteelBeamEndKind.EndPlate)
            {
                // Down from the top of the plate; the last row apart when it is not at the pitch of the others.
                var downs = grid.Alongs.Select(down => Round(down + plate.Box.MaxY)).ToArray();
                if (downs[0] < Edge || plate.Plate.Height - downs[^1] < Edge || grid.Acrosses[^1] - grid.Acrosses[0] > plate.Plate.Width - 2 * Edge) return null;
                var isLastApart = downs.Length > 2 && !SteelFrameGrid.IsEvenly(downs) && SteelFrameGrid.IsEvenly(downs[..^1]);
                if (!isLastApart && !SteelFrameGrid.IsEvenly(downs)) return null;
                var rows = isLastApart ? downs.Length - 1 : downs.Length;
                return end with
                {
                    End = end.End with
                    {
                        Plate = plate.Plate with
                        {
                            Holes = new SteelBeamHoles(grid.Diameter, rows, grid.Acrosses.Count, rows > 1 ? Round(downs[1] - downs[0]) : 3, grid.AcrossStep ?? 0, downs[0], isLastApart ? Round(plate.Plate.Height - downs[^1]) : null),
                        },
                    },
                };
            }

            if (!grid.IsEven) return null;
            var (span, middle) = (grid.Alongs[^1] - grid.Alongs[0], SteelFrameEnds.MiddleOf(parts, _isRight) ?? 0);
            var height = Math.Max(plate.Plate.Height, span + 3);
            return end with
            {
                End = end.End with
                {
                    Plate = plate.Plate with
                    {
                        Height = height, Width = Math.Max(plate.Plate.Width, grid.Acrosses[^1] - grid.Acrosses[0] + 3), FromEnd = Math.Max(0, Round(middle - height / 2)),
                        Holes = new SteelBeamHoles(grid.Diameter, grid.Alongs.Count, grid.Acrosses.Count, grid.AlongStep ?? 3, grid.AcrossStep ?? 0),
                    },
                },
            };
        }
    }

    /// <summary>Holes in rows and columns: where the rows are along, and where they are across.</summary>
    internal sealed record SteelFrameGrid(IReadOnlyList<double> Alongs, IReadOnlyList<double> Acrosses, double Diameter)
    {
        /// <summary>The rows and columns of those holes; null when they are not a whole grid of one diameter.</summary>
        internal static SteelFrameGrid Of(IReadOnlyList<SteelFrameHole> holes)
        {
            if (holes.Count == 0 || holes.Max(hole => hole.Diameter) - holes.Min(hole => hole.Diameter) > 0.01) return null;
            static double[] Line(IEnumerable<double> values) => values.Select(value => Math.Round(value, 4)).Distinct().OrderBy(value => value).ToArray();
            var grid = new SteelFrameGrid(Line(holes.Select(hole => hole.Along)), Line(holes.Select(hole => hole.Across)), holes[0].Diameter);
            return grid.Alongs.Count * grid.Acrosses.Count == holes.Count ? grid : null;
        }

        internal static bool IsEvenly(IReadOnlyList<double> line) => line.Count < 3 || Enumerable.Range(2, line.Count - 2).All(at => Math.Abs(line[at] - line[at - 1] - (line[1] - line[0])) < 0.01);

        public bool IsEven => IsEvenly(Alongs) && IsEvenly(Acrosses);

        /// <summary>Two holes across, as far to the front as to the back.</summary>
        public bool IsPair => Acrosses.Count == 2 && Math.Abs(Acrosses[0] + Acrosses[1]) < 0.01;

        public double Gage => Acrosses[^1] - Acrosses[0];

        public double? AlongStep => Alongs.Count > 1 ? Math.Round(Alongs[1] - Alongs[0], 4) : null;

        public double? AcrossStep => Acrosses.Count > 1 ? Math.Round(Acrosses[1] - Acrosses[0], 4) : null;
    }
}
