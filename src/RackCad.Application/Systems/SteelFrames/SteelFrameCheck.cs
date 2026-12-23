using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>Whether what the beam and a column of a frame have for each other agrees.</summary>
    public enum SteelFrameJointState
    {
        /// <summary>Hole in front of hole.</summary>
        Fits = 0,

        /// <summary>The beam has something for the column, and the column nothing for it.</summary>
        ColumnMissing,

        /// <summary>The column has something for the beam, and the beam nothing at its tip.</summary>
        BeamMissing,

        /// <summary>Each one is made for another way of joining them.</summary>
        Different,

        /// <summary>They are of the same way, and their holes are not in front of each other.</summary>
        HolesApart,

        /// <summary>Hole in front of hole, but the stiffeners of the column are where another beam pushed.</summary>
        StiffenersOff,

        /// <summary>None of the two has anything.</summary>
        None,
    }

    /// <summary>The ways a beam and a column meet: what of one goes with what of the other.</summary>
    public enum SteelFrameUnion
    {
        None = 0,

        /// <summary>A plate or the angles of the beam, on holes of the side of the column.</summary>
        Face,

        /// <summary>The bottom flange of the beam, on a seat or a bracket.</summary>
        Rest,

        /// <summary>Both flanges of the beam between two plates of the column, and its web on another one.</summary>
        Flanges,

        /// <summary>The web of the beam, on a plate of the column.</summary>
        Web,

        /// <summary>The beam over the cap of the column.</summary>
        Over,
    }

    /// <summary>The holes of the two pieces on a plane where they meet.</summary>
    public sealed record SteelFrameHolePair(SteelFramePlane Plane, IReadOnlyList<SteelFrameHole> Beam, IReadOnlyList<SteelFrameHole> Column)
    {
        /// <summary>Every hole of one has the one of the other in front of it.</summary>
        public bool Fits => Beam.All(IsMet) && Column.All(hole => Beam.Any(hole.Meets)) && Beam.Count == Column.Count;

        /// <summary>That hole of the beam has one of the column in front.</summary>
        public bool IsMet(SteelFrameHole ofBeam) => Column.Any(ofBeam.Meets);
    }

    /// <summary>
    /// I-88 (ADR-0087, D-81): the joint of a side of a frame, looked at: what the column has for the beam, what the beam has for it, and whether a bolt goes through both. It only looks: what
    /// would make them agree is of <see cref="SteelFrameFixes"/>.
    /// </summary>
    public sealed class SteelFrameJoint
    {
        // A sixteenth between what holds the beam and the beam is nothing; more, and the column was made for another one.
        private const double Level = SteelFrameHole.Near + 1e-6;

        /// <summary>What the beam may be moved to its side so its web is against its plate: a web is thicker than another one.</summary>
        internal const double Beside = 0.25;

        // Half an inch of a stiffener that is not in front of what pushes is still there.
        private const double InFront = 0.5;

        internal SteelFrameJoint(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            (Frame, Side) = (parts, side);
            Column = OfColumn();
            Beam = OfBeam();
            State = StateOf();
        }

        public SteelFrameParts Frame { get; }

        public SteelFramePlacedSide Side { get; }

        /// <summary>What the column has for the beam.</summary>
        public SteelFrameUnion Column { get; private set; }

        /// <summary>What the beam has at that tip.</summary>
        public SteelFrameUnion Beam { get; }

        public SteelFrameJointState State { get; }

        public bool Fits => State == SteelFrameJointState.Fits;

        /// <summary>They agree and there is not a bolt: it is welded on site.</summary>
        public bool IsWelded => Fits && Pairs.All(pair => pair.Beam.Count == 0);

        /// <summary>The holes of both, on each plane where they meet; empty when they do not meet.</summary>
        public IReadOnlyList<SteelFrameHolePair> Pairs { get; private set; } = Array.Empty<SteelFrameHolePair>();

        /// <summary>
        /// The holes the picture shows one over the other: of the planes where they meet, the first where they are not the same and, when all are, the one with more of them. When the two
        /// pieces do not meet, the ones each of them has where the other should have the same.
        /// </summary>
        public SteelFrameHolePair Shown => (Pairs.Count > 0 ? Pairs : PairsOf(Beam).Concat(PairsOf(Column))).OrderBy(pair => pair.Fits ? 1 : 0).ThenByDescending(pair => pair.Beam.Count + pair.Column.Count).FirstOrDefault();

        /// <summary>What holds the beam is not at its bottom: how much lower it is, or higher when it is negative.</summary>
        public double Drop { get; private set; }

        /// <summary>How far the plate of the column for the web of the beam is from it, at the side where it is: the web of a channel, or of an angle, is not in its middle.</summary>
        public double Aside { get; private set; }

        /// <summary>How far a stiffener of the column is from where the beam pushes: it has to be in front of its flange, or of the plate of its haunch (D-50).</summary>
        public double StiffenerOff { get; private set; }

        /// <summary>What the column is made for, with the beam it was made for; null when it is made for none at its side.</summary>
        internal SteelColumnArrival Arrival => Side.Arrival is int at ? Side.Side.Column.Arrivals[at] : null;

        /// <summary>The holes of the beam that count for the joint.</summary>
        internal int HolesOfBeam => Pairs.Sum(pair => pair.Beam.Count);

        // ------------------------------------------------------------------ what each piece has

        // One whose cap is made for a beam over it, and that is made for none at its side, waits for that one.
        private SteelFrameUnion OfColumn() => Side.Side.Column.Cap?.Holes != null && (Side.IsOver || Arrival == null) ? SteelFrameUnion.Over : Arrival?.Kind switch
        {
            null => SteelFrameUnion.None,
            SteelColumnArrivalKind.BeamPlate or SteelColumnArrivalKind.BeamAngles => SteelFrameUnion.Face,
            SteelColumnArrivalKind.FlangePlates => SteelFrameUnion.Flanges,
            SteelColumnArrivalKind.ShearTab => SteelFrameUnion.Web,
            _ => SteelFrameUnion.Rest,
        };

        private SteelFrameUnion OfBeam()
        {
            bool Has(SteelFramePlane plane) => SteelFrameEnds.JointOf(Frame.Beam, Side.IsRight, plane, SteelFrameEnds.MostAtSide).Count > 0;
            if (Side.IsOver) return SteelFrameEnds.UnionOf(Frame.Beam, Side.IsRight) == SteelFrameUnion.None ? SteelFrameUnion.None : SteelFrameUnion.Over;
            if (Frame.Beam.EndAt(Side.IsRight).Kind != SteelBeamEndKind.None) return SteelFrameUnion.Face;
            // A beam may have more holes than the ones of its joint: the ones the column is made for go first.
            return Column switch
            {
                SteelFrameUnion.Rest => Has(SteelFramePlane.Bottom),
                SteelFrameUnion.Web => Has(SteelFramePlane.Web),
                _ => false,
            } ? Column : SteelFrameEnds.AtSideOf(Frame.Beam, Side.IsRight);
        }

        // Against one of the two faces of the web; in a beam that lies down, or a tube, against its side.
        private double AsideOf()
        {
            if (Side.Parts.Pieces.FirstOrDefault(piece => piece.Kind == SteelColumnPieceKind.Tab && piece.Of == Side.Arrival) is not { } tab) return 0;
            var section = Frame.Beam.Section;
            var webs = section.TakesStiffeners && !section.IsUpright ? section.Boxes : section.WebBoxes;
            var (near, far) = (tab.Base.Min(point => point.Z) + Side.Shift, tab.Base.Max(point => point.Z) + Side.Shift);
            return Math.Min(Math.Abs(near - webs.Max(web => web.MaxZ)), Math.Abs(far - webs.Min(web => web.MinZ)));
        }

        private SteelFrameJointState StateOf()
        {
            if (Beam == SteelFrameUnion.None) return Column == SteelFrameUnion.None ? SteelFrameJointState.None : SteelFrameJointState.BeamMissing;
            // Its own holes on that side may be the ones of the beam; and a plate without them is welded there.
            if (Arrival == null && Beam == SteelFrameUnion.Face && FacePair() is var face && face.Fits) return Meet(SteelFrameUnion.Face, face);
            if (Column == SteelFrameUnion.None)
            {
                if (Beam == SteelFrameUnion.Over && Side.Side.Column.Cap != null && CapPair() is var cap && cap.Beam.Count == 0) return Meet(SteelFrameUnion.Over, cap);
                return SteelFrameJointState.ColumnMissing;
            }

            if (Beam != Column) return SteelFrameJointState.Different;
            Pairs = PairsOf(Beam);
            if (Beam is SteelFrameUnion.Rest or SteelFrameUnion.Flanges) Drop = Frame.Bottom - Side.Placed.Bottom;
            if (Beam is SteelFrameUnion.Web or SteelFrameUnion.Flanges) Aside = AsideOf();
            if (Beam == SteelFrameUnion.Face && Pairs[0].Column.Count == 0 && Pairs[0].Beam.Count > 0) return SteelFrameJointState.ColumnMissing;
            if (Pairs.All(pair => pair.Fits) && Math.Abs(Drop) <= Level && Aside <= Beside)
            {
                StiffenerOff = StiffenerOffOf();
                return StiffenerOff > InFront ? SteelFrameJointState.StiffenersOff : SteelFrameJointState.Fits;
            }

            // The holes for some angles are not the ones for a plate that were moved.
            return Beam == SteelFrameUnion.Face && Arrival.Kind == SteelColumnArrivalKind.BeamAngles != (Frame.Beam.EndAt(Side.IsRight).Kind == SteelBeamEndKind.WebAngles) ? SteelFrameJointState.Different : SteelFrameJointState.HolesApart;

            SteelFrameJointState Meet(SteelFrameUnion union, SteelFrameHolePair pair)
            {
                (Column, Pairs) = (union, new[] { pair });
                return SteelFrameJointState.Fits;
            }
        }

        // The stiffeners of the column are where the beam it was made for pushes: the one that comes may be deeper, or have another haunch.
        private double StiffenerOffOf()
        {
            if (Side.Placed is not { } placed || Side.Side.Column.Stiffeners.All(one => one.Arrival != Side.Arrival)) return 0;
            var comes = placed with { Beam = Frame.Beam, Arrival = placed.Arrival with { AtRightEnd = Side.IsRight } };
            return Math.Round(new[] { true, false }.Max(isAbove => Math.Abs(SteelColumnParts.PushOf(comes, isAbove) - SteelColumnParts.PushOf(placed, isAbove))), 6);
        }

        // ------------------------------------------------------------------ the holes

        private IReadOnlyList<SteelFrameHolePair> PairsOf(SteelFrameUnion union) => union switch
        {
            SteelFrameUnion.None => Array.Empty<SteelFrameHolePair>(),
            SteelFrameUnion.Face => new[] { FacePair() },
            SteelFrameUnion.Over => new[] { CapPair() },
            SteelFrameUnion.Web => new[] { PairAt(SteelFramePlane.Web) },
            SteelFrameUnion.Rest => new[] { PairAt(SteelFramePlane.Bottom) },
            _ => new[] { PairAt(SteelFramePlane.Bottom), PairAt(SteelFramePlane.Top), PairAt(SteelFramePlane.Web) },
        };

        // Of a plate, or of the angles, and of the side of the column: the ones it has for its beam, and of its other groups the ones that are in front of one of the beam.
        private SteelFrameHolePair FacePair()
        {
            var beam = Frame.Beam;
            var ofBeam = beam.PlateAt(Side.IsRight) is { } plate ? plate.Holes.Select(hole => new SteelFrameHole(-hole.Y, hole.Z, plate.Plate.Holes.Diameter, plate.Plate.Holes.Diameter)).ToArray()
                : beam.AnglesAt(Side.IsRight).SelectMany(angle => angle.Rows.Select(y => new SteelFrameHole(-y, angle.OtherHoleZ, beam.EndAt(Side.IsRight).Angles.HoleDiameter, beam.EndAt(Side.IsRight).Angles.HoleDiameter))).ToArray();
            var (parts, box) = (Side.Parts, Side.Section.Room(Side.Face).Box);
            SteelFrameHole On(SteelColumnFaceHole hole) => new SteelFrameHole(Frame.Top - hole.Y, hole.Room.At(0, hole.Across).Z + Side.Shift, hole.Height, hole.Width);
            var ofArrival = (Side.Placed?.Holes ?? Array.Empty<SteelColumnFaceHole>()).Select(On).ToArray();
            var others = parts.GroupHoles.Where(one => IsSame(one.Hole.Room.Box, box)).Select(one => On(one.Hole)).Where(hole => ofBeam.Any(hole.Meets) && !ofArrival.Any(hole.Meets));
            return new SteelFrameHolePair(SteelFramePlane.Face, ofBeam, ofArrival.Concat(others).ToArray());

            // The same flange, or the same web whichever side its hole was written from.
            static bool IsSame(SteelColumnBox one, SteelColumnBox other) => new[] { one.MinX - other.MinX, one.MaxX - other.MaxX, one.MinZ - other.MinZ, one.MaxZ - other.MaxZ }.All(off => Math.Abs(off) < 1e-6);
        }

        private SteelFrameHolePair CapPair()
        {
            var beam = Frame.Beam;
            double Along(double x) => Side.Towards * (Frame.Left.Tip + x - Side.Axis);
            var ofColumn = Side.Side.Column.Cap?.Holes is { } holes ? Side.Parts.CapHoles.Select(hole => new SteelFrameHole(Side.Towards * hole.X, hole.Z, holes.Diameter, holes.Diameter)).ToArray() : Array.Empty<SteelFrameHole>();
            // One that stands at the tip is not over anything.
            if (beam.EndAt(Side.IsRight).Kind is SteelBeamEndKind.EndPlate or SteelBeamEndKind.WebAngles) return new SteelFrameHolePair(SteelFramePlane.Cap, Array.Empty<SteelFrameHole>(), ofColumn);
            if (beam.PlateAt(Side.IsRight) is { } plate)
                return new SteelFrameHolePair(SteelFramePlane.Cap, plate.Holes.Select(hole => new SteelFrameHole(Along(hole.X), hole.Z, plate.Plate.Holes.Diameter, plate.Plate.Holes.Diameter)).ToArray(), ofColumn);
            var all = SteelFrameEnds.HolesOf(beam, Side.IsRight, SteelFramePlane.Bottom).Select(one => one.Place with { Along = Along(one.Hole.X) }).ToArray();
            // The ones over the cap; or, when there is none there, the ones the beam was made with.
            var cap = Side.Parts.Column.Content.Cap;
            var over = cap == null ? all.Take(0).ToArray() : all.Where(hole => Math.Abs(hole.Along - Side.Towards * cap.MoveX) <= cap.Width / 2 + 1e-6).ToArray();
            return new SteelFrameHolePair(SteelFramePlane.Cap, over.Length > 0 ? over
                : SteelFrameEnds.JointOf(beam, Side.IsRight, SteelFramePlane.Bottom, SteelFrameEnds.MostOver).Select(one => one.Place with { Along = Along(one.Hole.X) }).ToArray(), ofColumn);
        }

        // What the column has out of its side, and the holes of the beam that come to it.
        private SteelFrameHolePair PairAt(SteelFramePlane plane)
        {
            var (placed, arrival) = (Side.Placed, Side.Placed?.Arrival);
            var ofColumn = new List<SteelFrameHole>();
            void Rows(double from, double gage, double diameter, int rows = 1, double pitch = 0)
            {
                for (var row = 0; row < rows; row++)
                    foreach (var side in new[] { -1, 1 }) ofColumn.Add(new SteelFrameHole(from + row * pitch, side * gage / 2, diameter, diameter));
            }

            var (reach, high, low) = (0.0, double.NegativeInfinity, double.PositiveInfinity);
            if (plane == SteelFramePlane.Web)
            {
                if (arrival?.Tab is { } tab)
                {
                    (reach, high, low) = (tab.Width, Frame.Top - placed.TabTop, Frame.Top - placed.TabTop + tab.Height);
                    for (var row = 0; row < tab.Rows; row++) ofColumn.Add(new SteelFrameHole(tab.FromColumn, high + tab.FirstRow + row * tab.Pitch, tab.HoleDiameter, tab.HoleDiameter));
                }
            }
            else if (arrival?.FlangePlates is { } plates)
            {
                reach = plates.Reach;
                Rows(plates.FromColumn, plates.Gage, plates.HoleDiameter, plates.Rows, plates.Pitch);
            }
            else if (arrival?.Bracket is { } bracket)
            {
                reach = bracket.Reach;
                Rows(bracket.FromColumn, bracket.Gage, bracket.HoleDiameter);
            }
            else if (arrival?.Seat is { } seat)
            {
                reach = placed.Legs?.Out ?? 0;
                Rows(seat.FromColumn, seat.Gage, seat.HoleDiameter);
            }

            SteelFrameHole Out(SteelFrameHole hole) => hole with { Along = hole.Along + Side.Gap };
            if (Frame.Beam.EndAt(Side.IsRight).Kind != SteelBeamEndKind.None) return new SteelFrameHolePair(plane, Array.Empty<SteelFrameHole>(), ofColumn);
            var ofBeam = SteelFrameEnds.HolesOf(Frame.Beam, Side.IsRight, plane).Select(one => Out(one.Place)).Where(hole => hole.Along <= reach + 1e-6 && hole.Across >= high - 1e-6 && hole.Across <= low + 1e-6).ToArray();
            // None comes to it: the ones the beam has are somewhere else.
            return new SteelFrameHolePair(plane, ofBeam.Length > 0 ? ofBeam : SteelFrameEnds.JointOf(Frame.Beam, Side.IsRight, plane, SteelFrameEnds.MostAtSide).Select(one => Out(one.Place)).ToArray(), ofColumn);
        }

        // ------------------------------------------------------------------ in words

        public static string TitleOf(SteelFrameJointState state) => state switch
        {
            SteelFrameJointState.Fits => "Coinciden",
            SteelFrameJointState.ColumnMissing => "A la columna le falta su parte",
            SteelFrameJointState.BeamMissing => "A la viga le falta su parte",
            SteelFrameJointState.Different => "Cada pieza trae una unión distinta",
            SteelFrameJointState.HolesApart => "Los barrenos no caen juntos",
            SteelFrameJointState.StiffenersOff => "Los atiesadores no quedan frente a la viga",
            _ => "Ninguna de las dos trae la unión",
        };

        public string Title => TitleOf(State);

        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        /// <summary>Why they agree, or why they do not.</summary>
        public string Why => State switch
        {
            SteelFrameJointState.Fits when IsWelded => Side.IsOver ? "La placa de la viga y la tapa de la columna no traen barrenos: se sueldan en obra." : "La placa de la viga no trae barrenos: se suelda a la columna en obra.",
            SteelFrameJointState.Fits => HolesOfBeam == 1 ? "El barreno de la viga y el de la columna caen uno frente al otro." : HolesOfBeam + " barrenos de la viga y " + HolesOfBeam + " de la columna caen uno frente al otro.",
            SteelFrameJointState.ColumnMissing => "La viga trae " + OfBeamText + ". La columna no trae " + (Side.IsOver ? Side.Side.Column.Cap == null ? "una tapa donde apoyarla" : "barrenos en su tapa" : Beam == SteelFrameUnion.Face ? "esos barrenos " + WhereText : "con qué recibirla") + ".",
            SteelFrameJointState.BeamMissing => "La columna trae " + OfColumnText + ". La viga no trae nada en su punta.",
            SteelFrameJointState.Different => "La viga trae " + OfBeamText + ". La columna trae " + OfColumnText + ".",
            SteelFrameJointState.HolesApart => string.Join("; ", Gaps()) is var gaps ? SteelColumnSection.Capital(gaps) + "." + OtherBeamText : string.Empty,
            SteelFrameJointState.StiffenersOff => "Los barrenos caen uno frente al otro, pero un atiesador de la columna queda a " + Inches(StiffenerOff) + " de donde empuja la viga." + OtherBeamText,
            _ => "Elige cómo se unen y RackCad propone lo que lleva cada una.",
        };

        private string WhereText => "en su " + (Side.Section.Room(Side.Face).Part switch { SteelBeamSectionPart.Flange => "patín", SteelBeamSectionPart.Web => "alma", SteelBeamSectionPart.Leg => "ala", _ => "cara" });

        /// <summary>The column was made for a beam of another section, said in a sentence; empty when it was not.</summary>
        public string OtherBeamText => Side.Placed is { } placed && placed.Beam.Beam.Content.SectionId != Frame.Beam.Beam.Content.SectionId ? " La columna espera una viga " + placed.Beam.Section.Designation + " y llega una " + Frame.Beam.Section.Designation + "." : string.Empty;

        private static string Holes(int count, double diameter) => count == 0 ? "sin barrenos" : count + (count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(diameter);

        /// <summary>What the beam has at that tip, in a few words.</summary>
        public string OfBeamText
        {
            get
            {
                var end = Frame.Beam.EndAt(Side.IsRight);
                if (end.Kind is SteelBeamEndKind.EndPlate or SteelBeamEndKind.BearingPlate && end.Plate is { } plate)
                {
                    var haunch = Frame.Beam.Gussets.Any(one => one.IsRight == Side.IsRight) ? " con cartabón" : string.Empty;
                    return "placa de " + (end.Kind == SteelBeamEndKind.EndPlate ? "extremo" : "apoyo") + " de " + SteelBeamSizes.ThicknessText(plate.Thickness) + haunch
                        + (plate.Holes is not { Count: > 0 } holes ? ", sin barrenos" : (haunch.Length > 0 ? " y " : " con ") + Holes(holes.Count, holes.Diameter));
                }

                if (end.Kind == SteelBeamEndKind.WebAngles && end.Angles is { } angles) return (angles.AtBothSides ? "ángulos en el alma" : "un ángulo en el alma") + ", con " + Holes(angles.Rows * (angles.AtBothSides ? 2 : 1), angles.HoleDiameter);
                return Beam switch
                {
                    SteelFrameUnion.Flanges => "barrenos en sus dos patines" + (SteelFrameEnds.JointOf(Frame.Beam, Side.IsRight, SteelFramePlane.Web, SteelFrameEnds.MostAtSide).Count > 0 ? " y en el alma" : string.Empty),
                    SteelFrameUnion.Rest => "barrenos en su patín de abajo, para apoyarla",
                    SteelFrameUnion.Web => "barrenos en su alma, para una placa de cortante",
                    SteelFrameUnion.Over => "barrenos en su patín de abajo, para una tapa",
                    _ => "nada en su punta",
                };
            }
        }

        /// <summary>What the column has for the beam, in a few words.</summary>
        public string OfColumnText
        {
            get
            {
                if (Column == SteelFrameUnion.Over) return "una tapa " + (Side.Side.Column.Cap.Holes is { } holes ? "con " + Holes(Side.Parts.CapHoles.Count, holes.Diameter) + ", para una viga encima" : "sin barrenos");
                if (Arrival is not { } arrival) return Column == SteelFrameUnion.Face ? "barrenos " + WhereText : "nada para recibir a la viga";
                return arrival.Kind switch
                {
                    SteelColumnArrivalKind.BeamPlate => "barrenos " + WhereText + ", para una placa de extremo",
                    SteelColumnArrivalKind.BeamAngles => "barrenos " + WhereText + ", para los ángulos de la viga",
                    SteelColumnArrivalKind.FlangePlates => "placas en los patines y placa de cortante",
                    SteelColumnArrivalKind.ShearTab => "una placa de cortante",
                    SteelColumnArrivalKind.Bracket => "una ménsula",
                    _ => "un ángulo de asiento " + Side.Parts.NameOf(arrival.Seat?.SectionId),
                } + (Side.Side.Column.Stiffeners.Any(one => one.Arrival == Side.Arrival) ? ", y atiesadores" : string.Empty);
            }
        }

        // What is not the same, plane by plane.
        private IEnumerable<string> Gaps()
        {
            var said = new List<string>();
            if (Math.Abs(Drop) > Level)
                said.Add((Beam == SteelFrameUnion.Flanges ? "la placa de abajo" : Side.Placed.Arrival.Kind == SteelColumnArrivalKind.Seat ? "el asiento" : "la ménsula") + " queda " + Inches(Math.Abs(Drop)) + (Drop > 0 ? " abajo de la viga" : " adentro de la viga"));
            if (Aside > Beside) said.Add("la placa de cortante queda a " + Inches(Aside) + " del alma de la viga");
            foreach (var pair in Pairs.Where(pair => !pair.Fits))
            {
                var before = said.Count;
                var where = pair.Plane switch
                {
                    SteelFramePlane.Web when Beam == SteelFrameUnion.Flanges => " en el alma", SteelFramePlane.Top => " en el patín de arriba", SteelFramePlane.Bottom when Beam == SteelFrameUnion.Flanges => " en el patín de abajo", _ => string.Empty,
                };
                var (beam, column) = (pair.Beam, pair.Column);
                if (beam.Count != column.Count) said.Add(beam.Count + (beam.Count == 1 ? " barreno" : " barrenos") + " en la viga y " + column.Count + " en la columna" + where);
                if (beam.Count == 0 || column.Count == 0) continue;
                if (Math.Abs(beam[0].Diameter - column[0].Diameter) > 0.01) said.Add("Ø " + SteelBeamNumbers.Inches(beam[0].Diameter) + " en la viga y Ø " + SteelBeamNumbers.Inches(column[0].Diameter) + " en la columna" + where);
                string Long(IReadOnlyList<SteelFrameHole> holes) => Wide(holes.Select(hole => hole.Along)) is var length && length < 0.01 ? "una sola fila" : "separados " + Inches(length);
                double Wide(IEnumerable<double> values) => values.ToArray() is var all ? all.Max() - all.Min() : 0;
                if (pair.Plane != SteelFramePlane.Web && Math.Abs(Wide(beam.Select(hole => hole.Across)) - Wide(column.Select(hole => hole.Across))) is var gage && gage > 2 * SteelFrameHole.Near)
                    said.Add("gramil de " + Inches(Wide(beam.Select(hole => hole.Across))) + " en la viga y de " + Inches(Wide(column.Select(hole => hole.Across))) + " en la columna" + where);
                if (pair.Plane is SteelFramePlane.Bottom or SteelFramePlane.Top or SteelFramePlane.Web && Math.Abs(beam.Min(hole => hole.Along) - column.Min(hole => hole.Along)) > SteelFrameHole.Near)
                    said.Add("los de la viga quedan a " + Inches(beam.Min(hole => hole.Along)) + " del paño de la columna y los de la columna, a " + Inches(column.Min(hole => hole.Along)) + where);
                if (pair.Plane == SteelFramePlane.Cap && Math.Abs(Wide(beam.Select(hole => hole.Along)) - Wide(column.Select(hole => hole.Along))) > 2 * SteelFrameHole.Near)
                    said.Add("a lo largo, " + Long(beam) + " en la viga y " + Long(column) + " en la columna");
                if (said.Count == before) said.Add((pair.Plane is SteelFramePlane.Face or SteelFramePlane.Web ? "están a otras alturas" : "no están en el mismo lugar") + where);
            }

            return said;
        }
    }

    /// <summary>I-88 (ADR-0087): the two joints of a frame.</summary>
    public sealed class SteelFrameCheck
    {
        public SteelFrameCheck(SteelFrameParts parts)
        {
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            (Left, Right) = (new SteelFrameJoint(parts, parts.Left), new SteelFrameJoint(parts, parts.Right));
        }

        public SteelFrameParts Parts { get; }

        public SteelFrameJoint Left { get; }

        public SteelFrameJoint Right { get; }

        public SteelFrameJoint At(bool isRight) => isRight ? Right : Left;

        /// <summary>Both are the same joint: they are looked at, and made to agree, together.</summary>
        public bool AreEqual => Parts.AreJointsEqual && Left.State == Right.State;

        /// <summary>The ones that do not agree yet.</summary>
        public IReadOnlyList<SteelFrameJoint> Open => new[] { Left, Right }.Where(joint => !joint.Fits).ToArray();

        public bool Fits => Open.Count == 0;

        /// <summary>How many there are to fix; two equal ones are one.</summary>
        public int OpenCount => Fits ? 0 : AreEqual ? 1 : Open.Count;
    }
}
