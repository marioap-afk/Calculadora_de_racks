using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: the pictures of each tab of the page «Marco rígido», with their measures, on the sheets of the pages «Viga» and «Columna» and with their looks. They compute nothing of the
    /// frame: its pieces come in their place from <see cref="SteelFrameParts"/>, and their lines from <see cref="SteelFrameDetails"/>.
    /// </summary>
    internal static class SteelFramePictures
    {
        private const double MainWidth = SteelColumnPictures.MainWidth;
        private const double HalfWidth = SteelColumnPictures.HalfWidth;

        // The axis of a bolt that is seen from its side.
        private static readonly SteelBeamLook Axis = SteelBeamLooks.Dimension with { Dash = Dashes(9, 3, 2, 3) };

        /// <param name="isRight">The side the tab shows: false for column A.</param>
        internal static IReadOnlyList<SteelBeamPicture> Of(SteelFrameParts parts, SteelFramePageTab tab, bool isRight)
        {
            if (parts == null) return Array.Empty<SteelBeamPicture>();
            static SteelBeamPicture Main(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Main, sheet);
            static SteelBeamPicture Half(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Half, sheet);
            var side = parts.SideAt(isRight);
            switch (tab)
            {
                case SteelFramePageTab.Frame:
                    return new[] { Main(Front(parts, 390)), Main(PlanAndLateral(parts)), Main(SteelColumnPictures.Solid("El marco en 3D", SteelFrameDetails.Solid(parts), MainWidth, 320)) };
                case SteelFramePageTab.Joints:
                    var pictures = new List<SteelBeamPicture>
                    {
                        Main(JointSide(parts, side)), Half(JointFace(parts, side)), Half(SteelColumnPictures.Solid("En 3D", SteelFrameDetails.JointSolid(parts, side), HalfWidth, 330)),
                    };
                    if (SteelFrameDetails.JointTop(parts, side) is { } top) pictures.Add(Main(JointTop(parts, side, top)));
                    return pictures;
                case SteelFramePageTab.Columns:
                    return new[] { Main(Column(parts, side)) };
                case SteelFramePageTab.Beam:
                    return new[] { Main(Beam(parts)), Main(Front(parts, 380)) };
                case SteelFramePageTab.Bases:
                    return side.Parts.Column.Content.Base == null ? new[] { Main(SteelColumnPictures.BaseSolid(side.Parts, MainWidth, 340)) }
                        : new[] { Main(SteelColumnPictures.BasePlan(side.Parts)), Half(SteelColumnPictures.BaseSide(side.Parts)), Half(SteelColumnPictures.BaseSolid(side.Parts, HalfWidth, 240)) };
                default:
                    return Array.Empty<SteelBeamPicture>();
            }
        }

        private static DoubleCollection Dashes(params double[] lengths)
        {
            var dashes = new DoubleCollection(lengths);
            dashes.Freeze();
            return dashes;
        }

        // To a sixteenth: a number for whoever looks at the picture.
        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        private static string Feet(double value) => Math.Round(value / 12, 2).ToString("0.##", CultureInfo.InvariantCulture) + " ft";

        private static void Bubble(SteelBeamSheet sheet, double x, double y, string letter)
        {
            sheet.Circle(SteelBeamLooks.Dimension, x, y, 10);
            sheet.Text(letter, x, y, SteelBeamLooks.Title, isStrong: true);
        }

        // ------------------------------------------------------------------ the whole frame

        private static double GroundOf(SteelFrameParts parts) => -parts.Sides.Max(side => side.Parts.Column.Content.Base?.Grout ?? 0);

        private static SteelBeamSheet Front(SteelFrameParts parts, double height)
        {
            var isDifferent = Math.Abs(parts.Left.Height - parts.Right.Height) > 1e-6;
            var sheet = new SteelBeamSheet("Vista frontal del marco", MainWidth, height);
            var detail = SteelFrameDetails.Whole(parts, SteelColumnViewKind.Frontal);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, height, isDifferent ? 132 : 74, 60, 84, 78);
            SteelColumnPictures.Draw(sheet, frame, detail);

            var (left, right, ground, floor) = (frame.X(detail.Bounds.MinX) - 14, frame.X(detail.Bounds.MaxX) + 14, frame.Y(GroundOf(parts)), frame.Y(0));
            sheet.Line(SteelBeamLooks.Level, left - 8, ground, right + 8, ground);
            var isOfAxes = parts.Frame.SpanMode == SteelFrameSpanMode.Axes;
            sheet.Across(frame.X(isOfAxes ? parts.Left.Axis : parts.Left.Face), frame.X(isOfAxes ? parts.Right.Axis : parts.Right.Face), ground + 18,
                (isOfAxes ? "claro " : "claro entre caras ") + Inches(isOfAxes ? parts.SpanOfAxes : parts.SpanOfFaces) + " (" + Feet(isOfAxes ? parts.SpanOfAxes : parts.SpanOfFaces) + ")");
            foreach (var side in parts.Sides) Bubble(sheet, frame.X(side.Axis), ground + 54, side.Letter);

            // A height, and under it of what.
            void Tall(double to, double x, string of, bool isLeft)
            {
                sheet.Down(frame.Y(to), floor, x, Inches(to), isLeft);
                sheet.Text(of, isLeft ? x - 6 : x + 6, (frame.Y(to) + floor) / 2 + 13, SteelBeamLooks.Soft, isLeft ? 1 : 0, 10);
            }

            Tall(parts.Top, left, "a la viga", isLeft: true);
            Tall(parts.Right.Height, right, isDifferent ? "columna B" : "columna", isLeft: false);
            if (isDifferent) Tall(parts.Left.Height, left - 58, "columna A", isLeft: true);
            Tall(parts.Clear, frame.X(parts.Left.Axis + 0.34 * parts.SpanOfAxes), "libre", isLeft: false);
            sheet.Across(frame.X(parts.Left.Tip), frame.X(parts.Right.Tip), frame.Y(detail.Bounds.MaxY) - 10, "viga, de punta a punta " + Inches(parts.Beam.Beam.Length), isOver: true);
            sheet.Title(SteelColumnViews.LabelOf(SteelColumnViewKind.Frontal));
            return sheet;
        }

        private static SteelBeamSheet PlanAndLateral(SteelFrameParts parts)
        {
            const double H = 250, Room = 306;
            var sheet = new SteelBeamSheet("Vistas planta y lateral derecha del marco", MainWidth, H);
            sheet.Text(SteelColumnViews.LabelOf(SteelColumnViewKind.Planta), Room / 2, 12, SteelBeamLooks.Title, size: 12, isStrong: true);
            var plan = SteelFrameDetails.Whole(parts, SteelColumnViewKind.Planta);
            var frame = SteelColumnPictures.Fit(plan.Bounds, MainWidth, H, 14, 34, MainWidth - Room + 10, 66);
            SteelColumnPictures.Draw(sheet, frame, plan);
            var under = frame.Y(plan.Bounds.MinY);
            sheet.Across(frame.X(parts.Left.Axis), frame.X(parts.Right.Axis), under + 14, "de eje a eje " + Inches(parts.SpanOfAxes));
            foreach (var side in parts.Sides) Bubble(sheet, frame.X(side.Axis), under + 44, side.Letter);

            sheet.Text(SteelColumnViews.LabelOf(SteelColumnViewKind.LateralRight), (Room + MainWidth) / 2, 12, SteelBeamLooks.Title, size: 12, isStrong: true);
            var lateral = SteelFrameDetails.Whole(parts, SteelColumnViewKind.LateralRight);
            var other = SteelColumnPictures.Fit(lateral.Bounds, MainWidth, H, Room + 66, 34, 18, 30);
            SteelColumnPictures.Draw(sheet, other, lateral);
            var (left, right, ground) = (other.X(lateral.Bounds.MinX), other.X(lateral.Bounds.MaxX), other.Y(GroundOf(parts)));
            sheet.Line(SteelBeamLooks.Level, left - 18, ground, right + 12, ground);
            var top = Math.Max(parts.Right.Height, parts.Top);
            sheet.Down(other.Y(top), other.Y(0), left - 12, Inches(top), isLeft: true);
            return sheet;
        }

        // ------------------------------------------------------------------ a column and the beam, alone

        private static SteelBeamSheet Column(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            const double H = 500;
            var sheet = new SteelBeamSheet("La columna " + side.Letter + ", con lo de su unión", MainWidth, H);
            var detail = SteelFrameDetails.Column(side);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, 100, 32, 100, 30);
            SteelColumnPictures.Draw(sheet, frame, detail);
            var (left, right, ground) = (frame.X(detail.Bounds.MinX), frame.X(detail.Bounds.MaxX), frame.Y(GroundOf(parts)));
            sheet.Line(SteelBeamLooks.Level, left - 60, ground, right + 60, ground);
            sheet.Down(frame.Y(side.Height), frame.Y(0), left - 14, Inches(side.Height), isLeft: true);
            if (side.Joint.Over == null)
            {
                var isRest = side.Joint.Seat != null || side.Joint.Bracket != null;
                var at = isRest ? parts.Top - parts.Beam.Section.Height : parts.Top;
                sheet.Down(frame.Y(at), frame.Y(0), right + 14, Inches(at));
                sheet.Text(isRest ? "al apoyo" : "a la viga", right + 20, (frame.Y(at) + frame.Y(0)) / 2 + 14, SteelBeamLooks.Measure, 0);
            }

            sheet.Title("La columna " + side.Letter + ", con lo de su unión");
            return sheet;
        }

        private static SteelBeamSheet Beam(SteelFrameParts parts)
        {
            const double H = 210;
            var sheet = new SteelBeamSheet("La viga sola, con lo de sus puntas", MainWidth, H);
            var detail = SteelFrameDetails.Beam(parts);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, 24, 36, 24, 66);
            SteelColumnPictures.Draw(sheet, frame, detail);
            var (beam, under) = (parts.Beam, frame.Y(detail.Bounds.MinY));
            var start = parts.Left.Tip;
            sheet.Across(frame.X(start), frame.X(parts.Right.Tip), under + 14, "de punta a punta " + Inches(beam.Beam.Length));
            if (beam.Beam.Length - beam.CutLength > 1e-6) sheet.Across(frame.X(start + beam.ProfileStart), frame.X(start + beam.ProfileEnd), under + 40, "el perfil se corta a " + Inches(beam.CutLength));
            sheet.Title("La viga sola, con lo de sus puntas");
            return sheet;
        }

        // ------------------------------------------------------------------ a joint, near

        private static SteelBeamSheet JointSide(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            const double H = 420;
            var (joint, beam, s) = (side.Joint, parts.Beam.Section, side.Towards);
            var sheet = new SteelBeamSheet("La unión de la columna " + side.Letter + ", de lado", MainWidth, H);
            var detail = SteelFrameDetails.Joint(parts, side);
            // The measures of the column go at its back, and the ones of the beam before it.
            var isTwice = joint.EndPlate is { } both && (both.Above > 0 || both.Below > 0);
            var (behind, before) = (isTwice ? 138.0 : joint.EndPlate == null ? 118 : 96, joint.EndPlate?.Haunch != null ? 96.0 : 92);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, s > 0 ? behind : before, joint.Over != null ? 54 : joint.FlangePlates != null ? 64 : 42, s > 0 ? before : behind, 64);
            SteelColumnPictures.Draw(sheet, frame, detail);

            // From the face of the column, towards the beam.
            double X(double along) => frame.X(side.Face + s * along);
            double Y(double height) => frame.Y(height);
            var (top, bottom, after, behindOf) = (parts.Top, parts.Top - beam.Height, s > 0 ? 0 : 1, s > 0 ? 1 : 0);
            var far = s > 0 ? frame.X(detail.Bounds.MaxX) : frame.X(detail.Bounds.MinX);
            var back = (s > 0 ? frame.X(detail.Bounds.MinX) : frame.X(detail.Bounds.MaxX)) - s * 16;
            void Far(string text, double x, double y) => sheet.Text(text, x + s * 8, y, SteelBeamLooks.Measure, after);
            void Back(double from, double to, string text, string of = null, double more = 0)
            {
                sheet.Down(Y(from), Y(to), back - s * more, text, isLeft: s > 0);
                if (of != null) sheet.Text(of, back - s * (more + 6), (Y(from) + Y(to)) / 2 + 13, SteelBeamLooks.Measure, behindOf);
            }

            // A measure from the column, with its text past it, away from it.
            void Out(double to, double y, string text)
            {
                sheet.Across(X(0), X(to), y, string.Empty);
                Far(text, X(to), y);
            }

            void Bolt(double x, double from, double to) => sheet.Line(Axis, x, Y(from), x, Y(to));

            sheet.Line(SteelBeamLooks.Level, far, Y(top), far + s * 8, Y(top));
            Far("viga a " + Inches(top), far + s * 3, Y(top) - (joint.Over != null ? 8 : 0));

            if (joint.EndPlate is { } plate)
            {
                Back(top + plate.Above, top + plate.Above - side.EndPlate.Height, "placa " + Inches(side.EndPlate.Height));
                if (plate.Above > 0) Back(top + plate.Above, top, "sube " + Inches(plate.Above), more: 74);
                if (plate.Haunch == null && plate.Below > 0) Back(bottom, bottom - plate.Below, "baja " + Inches(plate.Below), more: 74);
                if (plate.Haunch is { } haunch)
                {
                    var start = joint.Gap + plate.Thickness;
                    sheet.Across(X(start), X(start + haunch.Along), Y(bottom - haunch.Tall - side.EndPlate.HaunchPlateTall) + 14, "a lo largo " + Inches(haunch.Along));
                    sheet.Down(Y(bottom), Y(bottom - haunch.Tall), X(start + haunch.Along) + s * 26, "alto " + Inches(haunch.Tall), isLeft: s < 0);
                }
            }

            if (joint.FlangePlates is { } plates)
            {
                var (over, length) = (top + plates.Shim + plates.Thickness, SteelFrameJoints.LengthOf(plates));
                foreach (var at in Enumerable.Range(0, plates.Rows).Select(row => X(plates.FromColumn + row * plates.Pitch)))
                {
                    Bolt(at, over + 1, top - beam.FlangeThickness - 1);
                    Bolt(at, bottom + beam.FlangeThickness + 1, bottom - plates.Thickness - 1);
                }

                sheet.Across(X(0), X(length), Y(bottom - plates.Thickness) + 18, "placa " + Inches(length));
                sheet.Across(X(0), X(plates.FromColumn), Y(over) - 18, string.Empty);
                if (plates.Rows > 1) sheet.Across(X(plates.FromColumn), X(plates.FromColumn + plates.Pitch), Y(over) - 18, string.Empty);
                Far("barrenos a " + Inches(plates.FromColumn) + (plates.Rows > 1 ? " y cada " + Inches(plates.Pitch) : string.Empty), X(plates.FromColumn + (plates.Rows > 1 ? plates.Pitch : 0)), Y(over) - 18);
                if (plates.Shim > 0) Far("calza de " + Inches(plates.Shim), X(length), Y(top + plates.Shim) - 6);
            }

            var arrival = side.Arrival is int own ? side.Parts.ArrivalAt(own) : null;
            if (joint.Seat is { } seat && arrival?.Legs is { } legs)
            {
                Bolt(X(seat.FromColumn), bottom + beam.FlangeThickness + 1.2, bottom - legs.Thickness - 1.2);
                Back(bottom, bottom - legs.Up, SteelBeamNumbers.Inches(legs.Up));
                Out(seat.FromColumn, Y(bottom - legs.Up) + 12, "barrenos a " + Inches(seat.FromColumn));
                sheet.Text("asiento a " + Inches(bottom), back, Y(bottom) - 10, SteelBeamLooks.Measure, behindOf);
            }

            if (joint.Bracket is { } bracket)
            {
                var low = Y(bottom - bracket.Thickness - bracket.RibHeight);
                Bolt(X(bracket.FromColumn), bottom + beam.FlangeThickness + 1.2, bottom - bracket.Thickness - 1.2);
                Back(bottom, bottom - bracket.Thickness - bracket.RibHeight, "alto " + Inches(bracket.Thickness + bracket.RibHeight));
                Out(bracket.Reach, low + 12, "sale " + Inches(bracket.Reach));
                Out(bracket.FromColumn, low + 30, "barrenos a " + Inches(bracket.FromColumn));
                sheet.Text("apoyo a " + Inches(bottom), back, Y(bottom) - 10, SteelBeamLooks.Measure, behindOf);
            }

            if (joint.Tab is { } tab && arrival != null)
            {
                Back(arrival.TabTop, arrival.TabTop - tab.Height.Value, Inches(tab.Height.Value), "cortante");
                if (joint.Kind == SteelFrameJointKind.ShearTab)
                {
                    Out(tab.FromColumn, Y(bottom) + 16, "barrenos a " + Inches(tab.FromColumn));
                    Out(tab.Width, Y(bottom) + 34, "ancho " + Inches(tab.Width));
                }
            }

            if (joint.Angles is { } angles && arrival != null)
            {
                Back(arrival.To, arrival.From, Inches(angles.Height.Value), "ángulos");
                Out(joint.Gap, Y(bottom) + 16, "la viga, " + Inches(joint.Gap) + " corta");
                if (angles.IsBolted) Out(angles.WebGage, Y(bottom) + 34, "barrenos a " + Inches(angles.WebGage));
            }

            if (joint.Over is { } cap)
            {
                var (thick, seatOf) = (cap.Bearing?.Thickness ?? 0, side.Height);
                foreach (var at in side.CapHoles.Select(hole => Math.Round(hole.X, 6)).Distinct()) Bolt(frame.X(side.Axis + at), bottom + beam.FlangeThickness + 1.2, seatOf - cap.CapThickness - 1.2);
                sheet.Down(Y(top), Y(bottom), far + s * 14, "viga " + Inches(beam.Height), isLeft: s < 0);
                if (cap.Overhang > 0) sheet.Across(frame.X(side.Tip), frame.X(side.Axis - s * side.Half), Y(top) - 10, "vuelo " + Inches(cap.Overhang), isOver: true);
                var edge = frame.X(side.Axis + s * Math.Max(cap.CapAlong.Value, cap.Bearing?.Along ?? 0) / 2);
                if (cap.Bearing is { } bearing) Far("viga: placa " + SteelBeamSizes.ThicknessText(bearing.Thickness) + " × " + Inches(bearing.Along.Value), edge, Y(bottom) + 10);
                Far((cap.Bearing != null ? "columna: placa " : "tapa ") + SteelBeamSizes.ThicknessText(cap.CapThickness) + " × " + Inches(cap.CapAlong.Value), edge, thick > 0 ? Y(bottom) + 25 : Y(seatOf - cap.CapThickness) + 10);
                sheet.Line(SteelBeamLooks.Level, frame.X(side.Axis - s * cap.CapAlong.Value / 2), Y(seatOf), back, Y(seatOf));
                sheet.Text("columna a", back - s * 4, Y(seatOf), SteelBeamLooks.Measure, behindOf);
                sheet.Text(Inches(seatOf), back - s * 4, Y(seatOf) + 14, SteelBeamLooks.Measure, behindOf);
                if (cap.CapGusset is { } gusset) sheet.Down(Y(seatOf - cap.CapThickness), Y(seatOf - cap.CapThickness - gusset.Tall), frame.X(side.Axis - s * cap.CapAlong.Value / 2) - s * 12, Inches(gusset.Tall), isLeft: s > 0);
            }

            sheet.Text(FootOf(side), MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title("La unión de la columna " + side.Letter + ", de lado");
            return sheet;
        }

        private static string FootOf(SteelFramePlacedSide side)
        {
            var joint = side.Joint;
            if (joint.Over is { } over)
                return over.Bearing != null ? "la placa de arriba es de la viga y la de abajo, de la columna" : joint.StiffenerThickness != null ? "los atiesadores de la viga van en línea con " + (side.Section.IsTube ? "las paredes del tubo" : "los patines de la columna") : "la viga va sin atiesadores";
            if (SteelFrameJoints.IsRigid(joint.Kind))
                return side.StiffenerHeights.Count == 0 ? "la columna va sin atiesadores"
                    : !side.Side.Top.GoesOn ? "los atiesadores de la columna van abajo; arriba trabaja la tapa"
                    : "los atiesadores de la columna van frente a" + (joint.FlangePlates != null ? " las placas" : joint.EndPlate.Haunch != null ? "l patín de arriba y a la placa del cartabón" : " los patines de la viga");
            return joint.Angles != null ? "los ángulos salen del taller puestos en la viga" : joint.Seat is { IsBolted: true } ? "el asiento va atornillado a la columna" : "lo que recibe a la viga sale del taller soldado a la columna";
        }

        private static SteelBeamSheet JointFace(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            const double H = 330;
            var (joint, beam) = (side.Joint, parts.Beam.Section);
            var sheet = new SteelBeamSheet("De frente a la columna " + side.Letter, HalfWidth, H);
            var detail = SteelFrameDetails.JointFace(parts, side);
            var frame = SteelColumnPictures.Fit(detail.Bounds, HalfWidth, H, 34, 58, 62, joint.Over != null ? 74 : 52);
            SteelColumnPictures.Draw(sheet, frame, detail);
            var (top, bottom) = (parts.Top, parts.Top - beam.Height);
            var (right, over, low) = (frame.X(detail.Bounds.MaxX) + 12, frame.Y(detail.Bounds.MaxY) - 12, frame.Y(detail.Bounds.MinY) + 14); // under the break of the column, so no text goes over it
            void Across(double wide, double y, string text, bool isOver = false) => sheet.Across(frame.X(-wide / 2), frame.X(wide / 2), y, text, isOver);
            // How far apart the rows of holes are, as many as can be read.
            void Rows(IEnumerable<double> heights)
            {
                var rows = heights.Select(height => Math.Round(height, 4)).Distinct().OrderByDescending(height => height).ToArray();
                for (var at = 0; at + 1 < rows.Length; at++)
                    if (frame.Y(rows[at + 1]) - frame.Y(rows[at]) > 13) sheet.Down(frame.Y(rows[at]), frame.Y(rows[at + 1]), right, Inches(rows[at] - rows[at + 1]));
            }

            static string Holes(int count, double diameter) => count + (count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(diameter);
            var arrival = side.Arrival is int own ? side.Parts.ArrivalAt(own) : null;
            string foot;
            if (joint.EndPlate is { } plate)
            {
                Across(plate.Gage, over, "gramil " + Inches(plate.Gage), isOver: true);
                Across(side.EndPlate.Width, low, "ancho " + Inches(side.EndPlate.Width));
                Rows(side.EndPlate.Rows.Select(row => top + plate.Above - row));
                foot = Holes(2 * side.EndPlate.Rows.Count, plate.HoleDiameter) + ", iguales en las dos";
            }
            else if (joint.FlangePlates is { } plates)
            {
                Across(plates.Width.Value, low, "ancho " + Inches(plates.Width.Value));
                foot = "la viga va punteada, entre las placas";
            }
            else if (joint.Seat is { } seat)
            {
                Across(seat.Length.Value, low, "largo " + Inches(seat.Length.Value));
                if (seat.IsBolted && arrival != null) Rows(arrival.Holes.Select(hole => hole.Y));
                foot = "la viga va punteada, sobre el asiento";
            }
            else if (joint.Bracket is { } bracket)
            {
                Across(bracket.Width.Value, low, "ancho " + Inches(bracket.Width.Value));
                sheet.Down(frame.Y(bottom), frame.Y(bottom - bracket.Thickness - bracket.RibHeight), right, Inches(bracket.Thickness + bracket.RibHeight));
                foot = "la viga va punteada, sobre la ménsula";
            }
            else if (joint.Angles is { } angles)
            {
                if (angles.AtBothSides) Across(beam.WebThickness + 2 * angles.OtherGage, over, "gramil " + Inches(beam.WebThickness + 2 * angles.OtherGage), isOver: true);
                if (arrival != null) Rows(arrival.Holes.Select(hole => hole.Y));
                foot = Holes(arrival?.Holes.Count ?? 0, angles.HoleDiameter) + ", iguales en los dos";
            }
            else if (joint.Over is { } cap)
            {
                Across(beam.Width, over, "viga " + Inches(beam.Width), isOver: true);
                sheet.Down(frame.Y(top), frame.Y(bottom), right, Inches(beam.Height));
                Across(cap.Gage.Value, low, "gramil " + Inches(cap.Gage.Value));
                Across(cap.CapAcross.Value, low + 24, (cap.Bearing == null ? "tapa " : Math.Abs(cap.Bearing.Across.Value - cap.CapAcross.Value) < 1e-6 ? "placas " : "la de abajo ") + Inches(cap.CapAcross.Value));
                foreach (var z in new[] { -cap.Gage.Value / 2, cap.Gage.Value / 2 }) sheet.Line(Axis, frame.X(z), frame.Y(bottom + beam.FlangeThickness + 1.2), frame.X(z), frame.Y(side.Height - cap.CapThickness - 1.2));
                foot = cap.Bearing != null ? "la viga, cortada, y las dos placas" : "la viga, cortada";
            }
            else
            {
                Rows(Enumerable.Range(0, joint.Tab.Rows.Value).Select(row => (arrival?.TabTop ?? top) - joint.Tab.FirstRow - row * joint.Tab.Pitch));
                foot = Holes(joint.Tab.Rows.Value, joint.Tab.HoleDiameter) + ", iguales en la placa y el alma";
            }

            sheet.Text(foot, HalfWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title("De frente a la columna");
            return sheet;
        }

        private static SteelBeamSheet JointTop(SteelFrameParts parts, SteelFramePlacedSide side, SteelColumnDetail detail)
        {
            const double H = 300;
            var (joint, s) = (side.Joint, side.Towards);
            var name = joint.Over is { } bolted ? bolted.Bearing != null ? "Las dos placas" : "La tapa" : joint.FlangePlates != null ? "La placa de arriba" : joint.Seat != null ? "El asiento" : "La ménsula";
            var sheet = new SteelBeamSheet(name + ", desde arriba", MainWidth, H);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, s > 0 ? 100 : 110, joint.Over?.Bolts == SteelFrameBolts.Both ? 70 : 52, s > 0 ? 110 : 100, 56);
            SteelColumnPictures.Draw(sheet, frame, detail);
            double X(double along) => frame.X(side.Face + s * along);
            var (far, over, under) = (s > 0 ? frame.X(detail.Bounds.MaxX) : frame.X(detail.Bounds.MinX), frame.Y(detail.Bounds.MaxY) - 12, frame.Y(detail.Bounds.MinY) + 14);
            void Gage(double gage) => sheet.Down(frame.Y(gage / 2), frame.Y(-gage / 2), far + s * 14, "gramil " + Inches(gage), isLeft: s < 0);
            var (count, diameter) = (2, 0.0);
            var foot = "la viga va punteada";
            if (joint.Over is { } cap)
            {
                void Centred(double along, double y, string text, bool isOver) => sheet.Across(frame.X(side.Axis - along / 2), frame.X(side.Axis + along / 2), y, text, isOver);
                (count, diameter) = (side.CapHoles.Count, cap.HoleDiameter);
                Gage(cap.Gage.Value);
                Centred(cap.CapAlong.Value, under, (cap.Bearing is { } own && Math.Abs(own.Along.Value - cap.CapAlong.Value) < 1e-6 ? "placas " : "tapa ") + Inches(cap.CapAlong.Value), isOver: false);
                sheet.Down(frame.Y(cap.CapAcross.Value / 2), frame.Y(-cap.CapAcross.Value / 2), (s > 0 ? frame.X(detail.Bounds.MinX) : frame.X(detail.Bounds.MaxX)) - s * 14, Inches(cap.CapAcross.Value), isLeft: s > 0);
                if (cap.Bolts != SteelFrameBolts.Outside) Centred(cap.InnerSpacing.Value, over, Inches(cap.InnerSpacing.Value), isOver: true);
                if (cap.Bolts != SteelFrameBolts.Inside) Centred(cap.OuterSpacing.Value, over - (cap.Bolts == SteelFrameBolts.Both ? 18 : 0), Inches(cap.OuterSpacing.Value), isOver: true);
                foot = cap.Bearing is { } bearing && (Math.Abs(bearing.Along.Value - cap.CapAlong.Value) > 1e-6 || Math.Abs(bearing.Across.Value - cap.CapAcross.Value) > 1e-6)
                    ? "la placa de la viga, la viga y la columna van punteadas" : "la columna y la viga van punteadas";
            }
            else if (joint.FlangePlates is { } plates)
            {
                (count, diameter) = (2 * plates.Rows, plates.HoleDiameter);
                Gage(plates.Gage.Value);
                sheet.Across(X(0), X(plates.FromColumn), over, Inches(plates.FromColumn), isOver: true);
                if (plates.Rows > 1) sheet.Across(X(plates.FromColumn), X(plates.FromColumn + plates.Pitch), over, Inches(plates.Pitch), isOver: true);
                sheet.Across(X(0), X(SteelFrameJoints.LengthOf(plates)), under, "placa " + Inches(SteelFrameJoints.LengthOf(plates)));
            }
            else
            {
                var (gage, from, reach) = joint.Seat is { } seat ? (seat.Gage.Value, seat.FromColumn, side.Parts.ArrivalAt(side.Arrival.Value)?.Legs?.Out ?? 0) : (joint.Bracket.Gage.Value, joint.Bracket.FromColumn, joint.Bracket.Reach);
                diameter = joint.Seat?.HoleDiameter ?? joint.Bracket.HoleDiameter;
                Gage(gage);
                sheet.Across(X(0), X(from), over, "barrenos a " + Inches(from), isOver: true);
                sheet.Across(X(0), X(reach), under, "sale " + Inches(reach));
            }

            sheet.Text(foot, MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title(name + ", desde arriba · " + count + " barrenos Ø " + SteelBeamNumbers.Inches(diameter));
            return sheet;
        }
    }
}
