using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>The end plate of a joint: its two measures, how far from its top edge each row of holes is, and what the plate of its haunch takes of its height.</summary>
    public sealed record SteelFramePlateShape(double Width, double Height, IReadOnlyList<double> Rows, double HaunchPlateTall);

    /// <summary>
    /// I-88 (ADR-0087): the nine ways of joining the beam to a column, each with the measures of the approved sketch (D-55 to D-65): a start to be changed, not a calculation of the
    /// connection. <see cref="Resolve"/> gives the ones that were not written, from the beam and the column.
    /// </summary>
    public static class SteelFrameJoints
    {
        private const double Hole = 0.8125; // for a bolt of 3/4"

        /// <summary>The joints of the list, in its three groups.</summary>
        public static IReadOnlyList<(string Name, IReadOnlyList<SteelFrameJointKind> Kinds)> Groups { get; } = new (string, IReadOnlyList<SteelFrameJointKind>)[]
        {
            ("Al costado de la columna, rígidas", new[] { SteelFrameJointKind.HaunchPlate, SteelFrameJointKind.EndPlate, SteelFrameJointKind.FlangePlates }),
            ("Al costado, dejan girar a la viga", new[] { SteelFrameJointKind.Seat, SteelFrameJointKind.Bracket, SteelFrameJointKind.ShearTab, SteelFrameJointKind.WebAngles }),
            ("La viga pasa sobre la columna", new[] { SteelFrameJointKind.OverPlates, SteelFrameJointKind.OverFlange }),
        };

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

        /// <summary>What that joint is, in one line.</summary>
        public static string AboutOf(SteelFrameJointKind kind) => kind switch
        {
            SteelFrameJointKind.HaunchPlate => "La placa va soldada a la viga y atornillada a la columna. El cartabón va abajo, cerrado con una placa.",
            SteelFrameJointKind.EndPlate => "Va soldada a la viga y atornillada a la columna.",
            SteelFrameJointKind.FlangePlates => "Tres placas soldadas a la columna. La viga entra entre ellas y se atornilla.",
            SteelFrameJointKind.Seat => "La viga se apoya en el ángulo y se atornilla por su patín de abajo.",
            SteelFrameJointKind.Bracket => "Una repisa de placa con cartabones. La viga se apoya y se atornilla por su patín de abajo.",
            SteelFrameJointKind.ShearTab => "Una placa soldada a la columna y atornillada al alma de la viga.",
            SteelFrameJointKind.WebAngles => "Van en el alma de la viga y se atornillan a la columna.",
            SteelFrameJointKind.OverPlates => "La columna lleva una placa arriba y la viga otra abajo. Se atornillan una con otra.",
            _ => "La columna lleva una placa arriba y la viga se atornilla a ella por los barrenos de su patín de abajo.",
        };

        /// <summary>A plate at the end of the beam, against the column.</summary>
        public static bool IsEndPlate(SteelFrameJointKind kind) => kind is SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate;

        /// <summary>The beam goes over the column.</summary>
        public static bool IsOver(SteelFrameJointKind kind) => kind is SteelFrameJointKind.OverPlates or SteelFrameJointKind.OverFlange;

        /// <summary>The joint pulls and pushes on the flange of the column, which takes stiffeners in front of it.</summary>
        public static bool IsRigid(SteelFrameJointKind kind) => IsEndPlate(kind) || kind == SteelFrameJointKind.FlangePlates;

        private static SteelFrameTab NewTab { get; } = new SteelFrameTab { Width = 4.5, Thickness = 0.375, HoleDiameter = Hole, Pitch = 3, FirstRow = 1.5, FromColumn = 3 };

        /// <summary>A joint of that kind as the page starts it.</summary>
        public static SteelFrameJoint New(SteelFrameJointKind kind) => kind switch
        {
            SteelFrameJointKind.HaunchPlate => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.125, StiffenerThickness = 0.5,
                EndPlate = new SteelFrameEndPlate { Thickness = 0.5, HoleDiameter = Hole, Gage = 5.5, Pitch = 3.5, Haunch = new SteelFrameHaunch(12, 6, 0.375, 0.5) },
            },
            SteelFrameJointKind.EndPlate => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.125, StiffenerThickness = 0.5, EndPlate = new SteelFrameEndPlate { Above = 3, Below = 3, Thickness = 0.625, HoleDiameter = Hole, Gage = 5.5, Pitch = 3.5 },
            },
            SteelFrameJointKind.FlangePlates => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.5, StiffenerThickness = 0.625, Tab = NewTab,
                FlangePlates = new SteelFrameFlangePlates { Thickness = 0.625, Shim = 0.25, HoleDiameter = Hole, Rows = 3, Pitch = 3, FromColumn = 2.5 },
            },
            SteelFrameJointKind.Seat => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.5, Seat = new SteelFrameSeat { SectionId = SteelColumnEditing.StartAngle, LongLegUp = true, HasTopAngle = true, HoleDiameter = Hole, FromColumn = 2.5 },
            },
            SteelFrameJointKind.Bracket => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.5,
                Bracket = new SteelFrameBracket { Reach = 10, Thickness = 0.5, Ribs = 2, RibHeight = 9, RibThickness = 0.5, HasTopAngle = true, HoleDiameter = Hole, FromColumn = 6 },
            },
            SteelFrameJointKind.ShearTab => new SteelFrameJoint { Kind = kind, Gap = 0.5, Tab = NewTab },
            SteelFrameJointKind.WebAngles => new SteelFrameJoint
            {
                Kind = kind, Gap = 0.5,
                Angles = new SteelFrameWebAngles { SectionId = SteelBeamEditing.StartAngle, LongLegOnWeb = true, AtBothSides = true, IsBolted = true, HoleDiameter = Hole, Pitch = 3, FirstRow = 1.25, WebGage = 2.25, OtherGage = 2.25 },
            },
            _ => new SteelFrameJoint
            {
                Kind = kind, StiffenerThickness = 0.5,
                Over = new SteelFrameOver { Overhang = 6, CapThickness = 0.75, HoleDiameter = Hole, Bearing = kind == SteelFrameJointKind.OverPlates ? new SteelFrameBearingPlate(0.5) : null },
            },
        };

        /// <summary>
        /// Another kind of joint in the same place. Between the two of a beam that goes over the column, what was written of the cap, of its bolts and of the overhang stays; their gage
        /// is another one: by the sides of the flange or through it.
        /// </summary>
        public static SteelFrameJoint WithKind(SteelFrameJoint joint, SteelFrameJointKind kind)
        {
            if (joint?.Kind == kind) return joint;
            var other = New(kind);
            return joint?.Over is { } over && IsOver(kind) ? other with { StiffenerThickness = joint.StiffenerThickness, Over = over with { Gage = null, Bearing = other.Over.Bearing } } : other;
        }

        // ------------------------------------------------------------------ the measures that were not written

        private static double Up(double value, double step) => Math.Ceiling(value / step - 1e-6) * step;

        /// <summary>As wide as the beam and a little more, for what it rests on.</summary>
        private static double WideFor(SteelBeamSection beam) => Math.Max(6, Math.Ceiling(beam.Width + 1.5));

        private static int RowsFor(SteelBeamSection beam, double less) => Math.Max(2, Math.Min(7, 1 + (int)Math.Floor((beam.Height - 2 * beam.FlangeThickness - less) / 3)));

        /// <summary>The wall of the column the beam comes to: of its flange, or of a tube.</summary>
        internal static double WallOf(SteelColumnSection column) => column.Room(SteelColumnFace.Right).Thickness;

        /// <summary>The joint with every measure: the ones written, and for the others what its beam and its column ask for. <paramref name="cap"/> is the one the column has of its own.</summary>
        public static SteelFrameJoint Resolve(SteelFrameJoint joint, SteelColumnSection column, SteelBeamSection beam, SteelColumnCap cap)
        {
            var gage = SteelColumnEditing.GageOf(beam);
            return joint with
            {
                Tab = joint.Tab is not { } tab ? null : (tab.Rows ?? RowsFor(beam, 5)) is var rows ? tab with { Rows = rows, Height = tab.Height ?? 2 * tab.FirstRow + (rows - 1) * tab.Pitch } : null,
                FlangePlates = joint.FlangePlates is not { } plates ? null : plates with { Width = plates.Width ?? Up(beam.Width + 0.5, 0.5), Gage = plates.Gage ?? gage },
                Seat = joint.Seat is not { } seat ? null : seat with { Length = seat.Length ?? WideFor(beam), Gage = seat.Gage ?? gage },
                Bracket = joint.Bracket is not { } bracket ? null : (bracket.Width ?? WideFor(beam)) is var width ? bracket with { Width = width, RibSpacing = bracket.RibSpacing ?? Math.Max(0, width - 1.5), Gage = bracket.Gage ?? gage } : null,
                Angles = joint.Angles is not { } angles ? null
                    : (angles.Rows ?? RowsFor(beam, 4)) is var count ? angles with { Rows = count, Height = angles.Height ?? 2 * angles.FirstRow + (count - 1) * angles.Pitch } : null,
                Over = joint.Over is not { } over ? null : Resolve(over, column, beam, cap, gage),
            };
        }

        private static SteelFrameOver Resolve(SteelFrameOver over, SteelColumnSection column, SteelBeamSection beam, SteelColumnCap cap, double flangeGage)
        {
            var bolts = over.Bolts ?? (column.IsTube ? SteelFrameBolts.Outside : SteelFrameBolts.Inside);
            // Through the two plates only, the bolts go by the sides of the flange and, with some of them by its sides, of a tube.
            var gage = over.Gage ?? (over.Bearing == null ? flangeGage : 2 * Up(Math.Max(beam.Width / 2, column.IsTube && bolts != SteelFrameBolts.Outside ? column.Deep / 2 : 0) + 1.5, 0.25));
            var inner = over.InnerSpacing ?? Math.Max(3, Math.Floor(column.Width - 2 * WallOf(column) - 5));
            var outer = over.OuterSpacing ?? Math.Ceiling(column.Width + 4);
            var along = over.CapAlong ?? (bolts == SteelFrameBolts.Inside ? Math.Max(cap?.Width ?? 0, Math.Ceiling(column.Width + 1)) : outer + 3);
            var across = over.CapAcross ?? Math.Max(Math.Max(cap?.Depth ?? 0, Math.Ceiling(column.Deep + 1)), gage + 3);
            return over with
            {
                Bolts = bolts, Gage = gage, InnerSpacing = inner, OuterSpacing = outer, CapAlong = along, CapAcross = across,
                Bearing = over.Bearing is not { } bearing ? null : bearing with { Along = bearing.Along ?? along, Across = bearing.Across ?? across },
            };
        }

        /// <summary>The holes of the cap of a beam that goes over the column, from the axis of the column: along the beam and across it.</summary>
        public static IReadOnlyList<(double X, double Z)> CapHolesOf(SteelFrameOver over)
        {
            var spacings = new List<double>();
            if (over.Bolts != SteelFrameBolts.Outside) spacings.Add(over.InnerSpacing.Value);
            if (over.Bolts != SteelFrameBolts.Inside) spacings.Add(over.OuterSpacing.Value);
            return spacings.SelectMany(spacing => Both.SelectMany(side => Both.Select(across => (side * spacing / 2, across * over.Gage.Value / 2)))).ToArray();
        }

        internal static readonly int[] Both = { -1, 1 };

        /// <summary>
        /// The end plate of the beam. Past the beam it has a row at 1 1/2" of its edge; the others start as close to the flange at the other side of it and go on by the pitch, and the last
        /// one is by the lower flange or, with a haunch, at its foot.
        /// </summary>
        public static SteelFramePlateShape ShapeOf(SteelFrameEndPlate plate, SteelBeamSection beam)
        {
            const int Most = 40;
            var (depth, flange) = (beam.Height, beam.FlangeThickness);
            var slope = plate.Haunch is { } haunch && haunch.Along > 0 ? haunch.PlateThickness * Math.Sqrt(haunch.Along * haunch.Along + haunch.Tall * haunch.Tall) / haunch.Along : 0;
            var height = plate.Haunch is { } under ? Math.Floor((plate.Above + depth + under.Tall + slope + 3.75) * 8 + 0.5 + 1e-9) / 8 : plate.Above + depth + plate.Below;
            var rows = new List<double>();
            var pitch = Math.Max(0.5, plate.Pitch);
            var at = plate.Above + 3;
            if (plate.Above >= 2.5)
            {
                rows.Add(1.5);
                at = 2 * plate.Above + flange - 1.5;
            }

            double Last() => rows.Count == 0 ? -9 : rows[^1];
            if (plate.Haunch != null)
            {
                for (; at <= plate.Above + depth - 3 + 1e-6 && rows.Count < Most; at += pitch) rows.Add(at);
                if (height - 1.5 - Last() >= 2.5) rows.Add(height - 1.5);
            }
            else
            {
                var isPast = plate.Below >= 2.5;
                var end = isPast ? height - 2 * plate.Below - flange + 1.5 : height - plate.Below - 3;
                for (; at <= end - 2.5 + 1e-6 && rows.Count < Most; at += pitch) rows.Add(at);
                if (end - Last() >= 2) rows.Add(end);
                if (isPast) rows.Add(height - 1.5);
            }

            return new SteelFramePlateShape(Math.Max(plate.Gage + 2.5, Math.Ceiling(beam.Width + 1)), height, rows, slope);
        }

        /// <summary>How long the plates of the flanges are: a hole and a half past their last row.</summary>
        public static double LengthOf(SteelFrameFlangePlates plates) => plates.FromColumn + (plates.Rows - 1) * plates.Pitch + 1.5;
    }
}
