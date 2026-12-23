using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>The ways of joining a beam to a column RackCad can put on both pieces. A frame does not keep it: it is seen in what they have.</summary>
    public enum SteelFrameJointKind
    {
        /// <summary>A plate at the end of the beam, with a gusset under it closed by another plate.</summary>
        HaunchPlate = 0,

        /// <summary>A plate at the end of the beam, past it.</summary>
        EndPlate,

        /// <summary>A plate over the beam and another under it, welded to the column, and one for its web.</summary>
        FlangePlates,

        /// <summary>The beam rests on an angle.</summary>
        Seat,

        /// <summary>The beam rests on a shelf of plate with gussets.</summary>
        Bracket,

        /// <summary>A plate welded to the column and bolted to the web of the beam.</summary>
        ShearTab,

        /// <summary>Angles on the web of the beam, which are pieces of it (D-25), bolted to the column.</summary>
        WebAngles,

        /// <summary>The beam goes over the column: a plate under the beam on the cap of the column.</summary>
        OverPlates,

        /// <summary>The beam goes over the column, bolted to its cap through its lower flange.</summary>
        OverFlange,
    }

    /// <summary>
    /// I-88 (D-55 to D-65): the names of the ways of joining a frame, and what each one starts with at the tip of the beam. The measures are the ones of the approved sketch: a start to be
    /// changed in the page of each piece, not a calculation of the connection.
    /// </summary>
    public static class SteelFrameJoints
    {
        private const double Hole = 0.8125; // for a bolt of 3/4"

        /// <summary>The ways, in the groups of the list.</summary>
        public static IReadOnlyList<(string Title, IReadOnlyList<SteelFrameJointKind> Kinds)> Groups { get; } = new (string, IReadOnlyList<SteelFrameJointKind>)[]
        {
            ("Al costado de la columna, rígidas", new[] { SteelFrameJointKind.HaunchPlate, SteelFrameJointKind.EndPlate, SteelFrameJointKind.FlangePlates }),
            ("Al costado, dejan girar a la viga", new[] { SteelFrameJointKind.Seat, SteelFrameJointKind.Bracket, SteelFrameJointKind.ShearTab, SteelFrameJointKind.WebAngles }),
            ("La viga pasa sobre la columna", new[] { SteelFrameJointKind.OverPlates, SteelFrameJointKind.OverFlange }),
        };

        public static IReadOnlyList<SteelFrameJointKind> All { get; } = Groups.SelectMany(group => group.Kinds).ToArray();

        public static string LabelOf(SteelFrameJointKind kind) => kind switch
        {
            SteelFrameJointKind.HaunchPlate => "Placa de extremo con cartabón",
            SteelFrameJointKind.EndPlate => "Placa de extremo",
            SteelFrameJointKind.FlangePlates => "Placas en los patines",
            SteelFrameJointKind.Seat => "Ángulo de asiento",
            SteelFrameJointKind.Bracket => "Ménsula",
            SteelFrameJointKind.ShearTab => "Placa de cortante",
            SteelFrameJointKind.WebAngles => "Ángulos en el alma",
            SteelFrameJointKind.OverPlates => "Encima, placa con placa",
            _ => "Encima, por su patín",
        };

        /// <summary>What each way is, in a line.</summary>
        public static string HintOf(SteelFrameJointKind kind) => kind switch
        {
            SteelFrameJointKind.HaunchPlate => "La viga lleva la placa y el cartabón; la columna, sus barrenos y atiesadores.",
            SteelFrameJointKind.EndPlate => "La viga lleva la placa, que sobresale arriba y abajo; la columna, sus barrenos y atiesadores.",
            SteelFrameJointKind.FlangePlates => "La columna lleva una placa arriba de la viga, otra abajo y una para su alma; la viga, sus barrenos.",
            SteelFrameJointKind.Seat => "La viga se apoya en un ángulo de la columna.",
            SteelFrameJointKind.Bracket => "La viga se apoya en una ménsula de placa con cartabones.",
            SteelFrameJointKind.ShearTab => "La columna lleva una placa que se atornilla al alma de la viga.",
            SteelFrameJointKind.WebAngles => "La viga lleva dos ángulos en el alma; la columna, sus barrenos.",
            SteelFrameJointKind.OverPlates => "La viga lleva una placa de apoyo y la columna una tapa; se atornillan una con otra, a los lados del patín.",
            _ => "El patín de abajo de la viga se atornilla a la tapa de la columna.",
        };

        /// <summary>What the column has for that way at its side; null for the ones that go on the piece of the beam or over the column.</summary>
        internal static SteelColumnArrivalKind? ReceiverOf(SteelFrameJointKind kind) => kind switch
        {
            SteelFrameJointKind.FlangePlates => SteelColumnArrivalKind.FlangePlates, SteelFrameJointKind.Seat => SteelColumnArrivalKind.Seat, SteelFrameJointKind.Bracket => SteelColumnArrivalKind.Bracket,
            SteelFrameJointKind.ShearTab => SteelColumnArrivalKind.ShearTab, _ => null,
        };

        /// <summary>The way that joint is of; null when its pieces do not say one.</summary>
        public static SteelFrameJointKind? KindOf(SteelFrameJoint joint) => joint.Beam switch
        {
            SteelFrameUnion.Face when joint.Frame.Beam.EndAt(joint.Side.IsRight).Kind == SteelBeamEndKind.WebAngles => SteelFrameJointKind.WebAngles,
            SteelFrameUnion.Face => joint.Frame.Beam.Gussets.Any(gusset => gusset.IsRight == joint.Side.IsRight) ? SteelFrameJointKind.HaunchPlate : SteelFrameJointKind.EndPlate,
            SteelFrameUnion.Flanges => SteelFrameJointKind.FlangePlates,
            SteelFrameUnion.Rest => joint.Arrival?.Kind == SteelColumnArrivalKind.Bracket ? SteelFrameJointKind.Bracket : SteelFrameJointKind.Seat,
            SteelFrameUnion.Web => SteelFrameJointKind.ShearTab,
            SteelFrameUnion.Over => joint.Frame.Beam.PlateAt(joint.Side.IsRight) != null ? SteelFrameJointKind.OverPlates : SteelFrameJointKind.OverFlange,
            _ => null,
        };

        /// <summary>That way keeps the beam from turning on the column.</summary>
        internal static bool IsRigid(SteelFrameJointKind kind) => kind is SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate or SteelFrameJointKind.FlangePlates;

        // ------------------------------------------------------------------ the starts of the beam

        /// <summary>What the tip of the beam starts with for a way that goes on it, at a column with that section turned to it; null for the others.</summary>
        internal static SteelFrameBeamEnd StartOf(SteelFrameJointKind kind, SteelBeamSection beam, SteelColumnSection column) => kind switch
        {
            SteelFrameJointKind.HaunchPlate => HaunchOf(beam, column),
            SteelFrameJointKind.EndPlate => new SteelFrameBeamEnd(new SteelBeamEnd(SteelBeamEndKind.EndPlate, PlateOf(beam, column))),
            SteelFrameJointKind.WebAngles => new SteelFrameBeamEnd(new SteelBeamEnd(SteelBeamEndKind.WebAngles, null, SteelBeamEditing.AnglesFor(beam))),
            SteelFrameJointKind.OverPlates or SteelFrameJointKind.OverFlange => OverOf(kind == SteelFrameJointKind.OverPlates, beam, column),
            _ => null,
        };

        // 5 1/2", or what leaves 1 1/4" to each edge of what the plate comes to.
        private static double GageOf(SteelColumnSection column) => Math.Max(2.5, Math.Min(5.5, Math.Floor((column.Room(SteelColumnFace.Right).Width - 2.5) * 2 + 1e-9) / 2));

        private static double WideOf(SteelBeamSection beam, double gage) => Math.Max(gage + 2.5, Math.Ceiling(beam.Width + 1 - 1e-9));

        // Level with the top of the beam and past the gusset under it: rows between its flanges, and one more down there.
        private static SteelFrameBeamEnd HaunchOf(SteelBeamSection beam, SteelColumnSection column)
        {
            const double Along = 12, Tall = 6, Closing = 0.5, Pitch = 3.5, First = 3, Edge = 1.5;
            var slope = Closing * Math.Sqrt(Along * Along + Tall * Tall) / Along;
            var height = Math.Round((beam.Height + Tall + slope + 3.75) * 8) / 8;
            var rows = Math.Max(1, 1 + (int)Math.Floor((beam.Height - 2 * First) / Pitch + 1e-9));
            var hasLower = height - Edge - (First + (rows - 1) * Pitch) >= 2.5;
            var gage = GageOf(column);
            return new SteelFrameBeamEnd(new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate
            {
                Width = WideOf(beam, gage), Height = height, Thickness = 0.5, HeightMode = SteelBeamPlateHeight.BelowTop, Holes = new SteelBeamHoles(Hole, rows, 2, Pitch, gage, First, hasLower ? Edge : null),
            }))
            {
                Gussets = new[] { new SteelBeamGusset { Ends = SteelBeamGussetEnds.Left, Place = SteelBeamGussetPlace.Below, Thickness = 0.375, Along = Along, Tall = Tall, Spacing = 4, Plate = new SteelBeamGussetPlate(Closing) } },
            };
        }

        // Three inches past the beam over and under it, with rows at one pitch that leave the flanges free for the nuts.
        private static SteelBeamPlate PlateOf(SteelBeamSection beam, SteelColumnSection column)
        {
            const double Past = 3, Edge = 1.5;
            var span = beam.Height + 2 * (Past - Edge);
            var gage = GageOf(column);
            var isInWay = gage / 2 < beam.Width / 2 + Hole / 2 + SteelBeamRules.NutRoom;
            var (rows, pitch) = Enumerable.Range(2, 18).Select(count => (Rows: count, Pitch: Math.Round(span / (count - 1) * 16) / 16)).Where(one => one.Pitch >= 2.5)
                .OrderBy(one => isInWay && Hits(one.Rows, one.Pitch) ? 1 : 0).ThenBy(one => Math.Abs(one.Pitch - 3.5)).First();
            return new SteelBeamPlate { Width = WideOf(beam, gage), Height = (rows - 1) * pitch + 2 * Edge, Thickness = 0.625, Holes = new SteelBeamHoles(Hole, rows, 2, pitch, gage) };

            bool Hits(int count, double step)
            {
                var middle = beam.Height / 2 - beam.FlangeThickness / 2;
                return Enumerable.Range(0, count).Select(row => (row - (count - 1) / 2.0) * step).Any(y => Math.Abs(Math.Abs(y) - middle) < beam.FlangeThickness / 2 + Hole / 2 + SteelBeamRules.NutRoom);
            }
        }

        // Between the flanges of the column, or out of a tube, whose inside has no room for a nut; with its plate, at the sides of the flange of the beam (D-65).
        private static SteelFrameBeamEnd OverOf(bool hasPlate, SteelBeamSection beam, SteelColumnSection column)
        {
            var along = column.IsTube ? Math.Ceiling(column.Width + 4 - 1e-9) : Math.Max(3, Math.Floor(column.Width - 2 * column.FlangeThickness - 5 + 1e-9));
            var gage = hasPlate ? 2 * Math.Ceiling((beam.Width / 2 + 1.5) * 4 - 1e-6) / 4 : SteelColumnEditing.GageOf(beam);
            var middle = column.Width / 2 + SteelFrameEditing.StartOverhang;
            if (!hasPlate)
                return new SteelFrameBeamEnd(SteelBeamEnd.Nothing) { Holes = new[] { FlangeGroup(Hole, 2, gage, 2, along, middle - along / 2) }, Stiffeners = StiffenersOver(beam, column, middle) };
            var (height, width) = (Math.Max(along + 3, Math.Ceiling(column.Width + 1 - 1e-9)), Math.Max(gage + 3, Math.Ceiling(column.Deep + 1 - 1e-9)));
            return new SteelFrameBeamEnd(new SteelBeamEnd(SteelBeamEndKind.BearingPlate, BearingOf(Hole, 2, along, 2, gage, height, width, middle))) { Stiffeners = StiffenersOver(beam, column, middle) };
        }

        /// <summary>A plate under the beam, with its holes around that place.</summary>
        internal static SteelBeamPlate BearingOf(double hole, int along, double pitch, int across, double gage, double height, double width, double middle) => new SteelBeamPlate
        {
            Width = width, Height = height, Thickness = 0.5, FromEnd = Math.Max(0, middle - height / 2), Holes = new SteelBeamHoles(hole, along, across, pitch, gage),
        };

        /// <summary>Holes of the bottom flange: so many across it, and so many along the beam.</summary>
        internal static SteelBeamHoleGroup FlangeGroup(double hole, int across, double gage, int along, double pitch, double at) => new SteelBeamHoleGroup
        {
            Place = SteelBeamHolePlace.BottomFlange, Diameter = hole, Rows = across, RowSpacing = gage, Columns = along, ColumnSpacing = pitch, At = at, Every = 24,
        };

        /// <summary>The stiffeners of a beam in front of the two flanges of the column under it, or of the two walls of a tube; none in a section that does not take them.</summary>
        internal static IReadOnlyList<SteelBeamStiffener> StiffenersOver(SteelBeamSection beam, SteelColumnSection column, double axis) =>
            !beam.TakesCopes || column.Room(SteelColumnFace.Right).Part is not (SteelBeamSectionPart.Flange or SteelBeamSectionPart.Wall) ? Array.Empty<SteelBeamStiffener>() : new[]
            {
                new SteelBeamStiffener { Count = 2, Spacing = Math.Round(column.Width - Wall(column), 4), At = Math.Round(axis - (column.Width - Wall(column)) / 2, 4), Thickness = 0.5, Clip = 0.75 },
            };

        private static double Wall(SteelColumnSection column) => column.Room(SteelColumnFace.Right).Thickness;
    }
}
