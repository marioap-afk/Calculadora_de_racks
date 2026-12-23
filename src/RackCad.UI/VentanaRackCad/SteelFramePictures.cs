using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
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

        private static SteelBeamPicture Main(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Main, sheet);

        private static SteelBeamPicture Half(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Half, sheet);

        /// <summary>The frame whole: the three views and the solid.</summary>
        internal static IReadOnlyList<SteelBeamPicture> Whole(SteelFrameParts parts) => parts == null ? Array.Empty<SteelBeamPicture>()
            : new[] { Main(Front(parts, 390)), Main(PlanAndLateral(parts)), Main(SteelColumnPictures.Solid("El marco en 3D", SteelFrameDetails.Solid(parts), MainWidth, 320)) };

        /// <summary>A joint that agrees.</summary>
        internal static IReadOnlyList<SteelBeamPicture> Joint(SteelFrameJoint joint)
        {
            var near = SteelFrameDetails.NearOf(joint.Frame, joint.Side);
            var pictures = new List<SteelBeamPicture>
            {
                Main(JointSide(joint, near)), Half(HolesOf(joint, "Los barrenos de las dos piezas")),
                Half(SteelColumnPictures.Solid("Separadas, en 3D", SteelFrameDetails.JointApart(joint.Frame, joint.Side, near), HalfWidth, HolesHeight)),
            };
            if (SteelFrameDetails.JointTop(joint) is { } top) pictures.Add(Main(JointTop(joint, top)));
            return pictures;
        }

        /// <summary>A joint that does not agree beside the same one with a proposal: at the left as it is, with what goes or moves in red; at the right with the proposal, with what is new in green.</summary>
        internal static IReadOnlyList<SteelBeamPicture> BeforeAndAfter(SteelFrameJoint before, SteelFrameJoint after)
        {
            var near = SteelFrameDetails.NearOf(before.Frame, after.Frame, before.Side.IsRight);
            SteelBeamPicture Apart(SteelFrameJoint one, SteelFrameJoint other, SteelColumnMark mark, string when) =>
                Half(SteelColumnPictures.Solid(when + ", separadas", SteelFrameDetails.JointApart(one.Frame, one.Side, near, other.Frame, mark), HalfWidth, 270));
            SteelBeamPicture Side(SteelFrameJoint one, SteelFrameJoint other, SteelColumnMark mark, string when)
            {
                var sheet = new SteelBeamSheet(when + ", de lado", HalfWidth, 230);
                var detail = SteelFrameDetails.Joint(one.Frame, one.Side, near, other.Frame, mark);
                SteelColumnPictures.Draw(sheet, SteelColumnPictures.Fit(detail.Bounds, HalfWidth, 230, 14, 32, 14, 16), detail);
                sheet.Title(when + ", de lado");
                return Half(sheet);
            }

            const string Now = "Así están", With = "Con la propuesta";
            return new[]
            {
                Apart(before, after, SteelColumnMark.Gone, Now), Apart(after, before, SteelColumnMark.New, With), Side(before, after, SteelColumnMark.Gone, Now), Side(after, before, SteelColumnMark.New, With),
                Half(HolesOf(before, Now + ", sus barrenos")), Half(HolesOf(after, With + ", sus barrenos")),
            };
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

        private static double GroundOf(SteelFrameParts parts) => -parts.Sides.Max(side => side.Side.Column.Base?.Grout ?? 0);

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
            sheet.Across(frame.X(isOfAxes ? parts.Left.Axis : parts.Left.Inner), frame.X(isOfAxes ? parts.Right.Axis : parts.Right.Inner), ground + 18,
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

        // ------------------------------------------------------------------ a joint, near

        private const double HolesHeight = 270;

        private static SteelBeamSheet JointSide(SteelFrameJoint joint, SteelFrameNear near)
        {
            const double H = 420;
            var (parts, side) = (joint.Frame, joint.Side);
            var (beam, s, placed, name) = (parts.Beam.Section, side.Towards, side.Placed, "La unión de la columna " + side.Letter + ", de lado");
            var sheet = new SteelBeamSheet(name, MainWidth, H);
            var detail = SteelFrameDetails.Joint(parts, side, near);
            var plate = parts.Beam.PlateAt(side.IsRight);
            var end = plate?.Kind == SteelBeamEndKind.EndPlate ? plate : null;
            var gusset = parts.Beam.Gussets.Where(one => one.IsRight == side.IsRight && !one.IsAbove).Take(1).ToArray();
            var plates = placed?.Arrival.FlangePlates;
            // The measures of the column go at its back, and the ones of the beam before it.
            var isTwice = end != null && (end.Box.MaxY > 1e-6 || (gusset.Length == 0 && end.Box.MinY < -beam.Height - 1e-6));
            var (behind, before) = (isTwice ? 138.0 : end == null ? 118 : 96, 96.0);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, s > 0 ? behind : before, side.IsOver ? 54 : plates != null ? 64 : 42, s > 0 ? before : behind, 64);
            SteelColumnPictures.Draw(sheet, frame, detail);

            // From what the beam comes to, towards the beam.
            var contact = side.Axis + s * side.Contact;
            double X(double along) => frame.X(contact + s * along);
            double Y(double height) => frame.Y(height);
            var (top, bottom, after, behindOf) = (parts.Top, parts.Bottom, s > 0 ? 0 : 1, s > 0 ? 1 : 0);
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
            Far("viga a " + Inches(top), far + s * 3, Y(top) - (side.IsOver ? 8 : 0));

            if (end != null)
            {
                Back(top + end.Box.MaxY, top + end.Box.MinY, "placa " + Inches(end.Box.MaxY - end.Box.MinY));
                if (end.Box.MaxY > 1e-6) Back(top + end.Box.MaxY, top, "sube " + Inches(end.Box.MaxY), more: 74);
                if (gusset.Length == 0 && -beam.Height - end.Box.MinY > 1e-6) Back(bottom, top + end.Box.MinY, "baja " + Inches(-beam.Height - end.Box.MinY), more: 74);
            }

            foreach (var one in gusset)
            {
                var (x0, x1, y0, y1) = (one.Triangle.Min(point => point.X), one.Triangle.Max(point => point.X), one.Triangle.Min(point => point.Y), one.Triangle.Max(point => point.Y));
                var out_ = s > 0 ? x1 : x0;
                sheet.Across(frame.X(parts.Left.Tip + (s > 0 ? x0 : x1)), frame.X(parts.Left.Tip + out_), Y(top + y0) + 18, "a lo largo " + Inches(x1 - x0));
                sheet.Down(Y(top + y1), Y(top + y0), frame.X(parts.Left.Tip + out_) + s * 26, "alto " + Inches(y1 - y0), isLeft: s < 0);
            }

            if (plates != null)
            {
                var over = top + plates.Shim + plates.Thickness;
                foreach (var at in Enumerable.Range(0, plates.Rows).Select(row => X(plates.FromColumn + row * plates.Pitch)))
                {
                    Bolt(at, over + 1, top - beam.FlangeThickness - 1);
                    Bolt(at, bottom + beam.FlangeThickness + 1, bottom - plates.Thickness - 1);
                }

                sheet.Across(X(0), X(plates.Reach), Y(bottom - plates.Thickness) + 18, "placa " + Inches(plates.Reach));
                sheet.Across(X(0), X(plates.FromColumn), Y(over) - 18, string.Empty);
                if (plates.Rows > 1) sheet.Across(X(plates.FromColumn), X(plates.FromColumn + plates.Pitch), Y(over) - 18, string.Empty);
                Far("barrenos a " + Inches(plates.FromColumn) + (plates.Rows > 1 ? " y cada " + Inches(plates.Pitch) : string.Empty), X(plates.FromColumn + (plates.Rows > 1 ? plates.Pitch : 0)), Y(over) - 18);
                if (plates.Shim > 0) Far("calza de " + Inches(plates.Shim), X(plates.Reach), Y(top + plates.Shim) - 6);
            }

            if (placed?.Arrival.Seat is { } seat && placed.Legs is { } legs)
            {
                Bolt(X(seat.FromColumn), bottom + beam.FlangeThickness + 1.2, bottom - legs.Thickness - 1.2);
                Back(bottom, bottom - legs.Up, SteelBeamNumbers.Inches(legs.Up));
                Out(seat.FromColumn, Y(bottom - legs.Up) + 12, "barrenos a " + Inches(seat.FromColumn));
                sheet.Text("asiento a " + Inches(bottom), back, Y(bottom) - 10, SteelBeamLooks.Measure, behindOf);
            }

            if (placed?.Arrival.Bracket is { } bracket)
            {
                var low = Y(bottom - bracket.Thickness - bracket.RibHeight);
                Bolt(X(bracket.FromColumn), bottom + beam.FlangeThickness + 1.2, bottom - bracket.Thickness - 1.2);
                Back(bottom, bottom - bracket.Thickness - bracket.RibHeight, "alto " + Inches(bracket.Thickness + bracket.RibHeight));
                Out(bracket.Reach, low + 12, "sale " + Inches(bracket.Reach));
                Out(bracket.FromColumn, low + 30, "barrenos a " + Inches(bracket.FromColumn));
                sheet.Text("apoyo a " + Inches(bottom), back, Y(bottom) - 10, SteelBeamLooks.Measure, behindOf);
            }

            if (placed?.Arrival.Tab is { } tab)
            {
                Back(placed.TabTop, placed.TabTop - tab.Height, Inches(tab.Height), "cortante");
                if (plates == null)
                {
                    Out(tab.FromColumn, Y(bottom) + 16, "barrenos a " + Inches(tab.FromColumn));
                    Out(tab.Width, Y(bottom) + 34, "ancho " + Inches(tab.Width));
                }
            }

            foreach (var angle in parts.Beam.AnglesAt(side.IsRight).Take(1)) Back(top + angle.MaxY, top + angle.MinY, Inches(angle.MaxY - angle.MinY), "ángulos");

            if (side.IsOver && side.Side.Column.Cap is { } cap)
            {
                var (seatOf, middle) = (side.Height, side.Axis + side.Parts.Column.Content.Cap.MoveX);
                foreach (var at in side.Parts.CapHoles.Select(hole => Math.Round(hole.X, 6)).Distinct()) Bolt(frame.X(side.Axis + at), bottom + beam.FlangeThickness + 1.2, seatOf - cap.Thickness - 1.2);
                sheet.Down(Y(top), Y(bottom), far + s * 14, "viga " + Inches(beam.Height), isLeft: s < 0);
                if (side.Overhang > 0) sheet.Across(frame.X(side.Tip), frame.X(side.Axis - s * side.Half), Y(top) - 10, "vuelo " + Inches(side.Overhang), isOver: true);
                var wide = side.Parts.Column.Content.Cap.Width;
                var edge = frame.X(side.Axis + s * Math.Max(wide, plate == null ? 0 : plate.Box.MaxX - plate.Box.MinX) / 2);
                if (plate != null) Far("viga: placa " + SteelBeamSizes.ThicknessText(plate.Plate.Thickness) + " × " + Inches(plate.Box.MaxX - plate.Box.MinX), edge, Y(bottom) + 10);
                Far((plate != null ? "columna: tapa " : "tapa ") + SteelBeamSizes.ThicknessText(cap.Thickness) + " × " + Inches(wide), edge, plate != null ? Y(bottom) + 25 : Y(seatOf - cap.Thickness) + 10);
                sheet.Line(SteelBeamLooks.Level, frame.X(middle - s * wide / 2), Y(seatOf), back, Y(seatOf));
                sheet.Text("columna a", back - s * 4, Y(seatOf), SteelBeamLooks.Measure, behindOf);
                sheet.Text(Inches(seatOf), back - s * 4, Y(seatOf) + 14, SteelBeamLooks.Measure, behindOf);
            }

            sheet.Text(FootOf(joint), MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title(name);
            return sheet;
        }

        // Of whom is what is seen.
        private static string FootOf(SteelFrameJoint joint) => joint.IsWelded ? "se suelda en obra"
            : joint.Side.IsOver ? joint.Frame.Beam.PlateAt(joint.Side.IsRight) != null ? "la placa de arriba es de la viga y la de abajo, de la columna" : "la tapa es de la columna"
            : joint.Beam == SteelFrameUnion.Face ? joint.Frame.Beam.PlateAt(joint.Side.IsRight) != null ? "la placa es de la viga; los barrenos de enfrente, de la columna" : "los ángulos son de la viga; los barrenos de enfrente, de la columna"
            : "lo que recibe a la viga es de la columna; los barrenos de la viga, de la viga";

        // ------------------------------------------------------------------ the holes of both, one over the other

        private static readonly SteelBeamLook Together = new SteelBeamLook(SteelBeamLooks.New.Stroke, SteelBeamLooks.New.Fill, 1.3);
        private static readonly SteelBeamLook OnlyBeam = new SteelBeamLook(SteelBeamLooks.Plate.Stroke, null, 2.2);
        private static readonly SteelBeamLook OnlyColumn = new SteelBeamLook(SteelBeamLooks.Measure, null, 2);

        private static SteelBeamLook LookOf(SteelFrameAreaKind kind) => kind switch
        {
            SteelFrameAreaKind.Column => SteelBeamLooks.Steel, SteelFrameAreaKind.Beam => SteelBeamLooks.Other, _ => SteelBeamLooks.Plate,
        };

        private static SteelBeamSheet HolesOf(SteelFrameJoint joint, string title)
        {
            const double Room = 40;
            var sheet = new SteelBeamSheet(title, HalfWidth, HolesHeight);
            sheet.Title(title);
            if (SteelFrameDetails.HolesOf(joint) is not { } picture)
            {
                sheet.Text("todavía sin barrenos", HalfWidth / 2, HolesHeight / 2, SteelBeamLooks.Soft);
                return sheet;
            }

            var (minX, maxX) = (picture.Areas.Min(area => area.MinX), picture.Areas.Max(area => area.MaxX));
            var (minY, maxY) = (picture.Areas.Min(area => area.MinY), picture.Areas.Max(area => area.MaxY));
            foreach (var (middle, _, _, _) in picture.Holes) (minX, maxX, minY, maxY) = (Math.Min(minX, middle.X - 1), Math.Max(maxX, middle.X + 1), Math.Min(minY, middle.Y - 1), Math.Max(maxY, middle.Y + 1));
            var frame = SteelBeamFrame.Fit(minX, maxX, minY, maxY, HalfWidth, HolesHeight, 14, 28, 14, Room);
            foreach (var area in picture.Areas.OrderBy(area => area.IsDashed ? 1 : 0))
                sheet.Box(area.IsDashed ? SteelBeamLooks.SteelHidden : SteelBeamLooks.Faded(LookOf(area.Kind)), frame.X(area.MinX), frame.Y(area.MaxY), frame.X(area.MaxX), frame.Y(area.MinY));
            foreach (var (middle, diameter, isOfBeam, isOfColumn) in picture.Holes)
            {
                var (x, y, radius) = (frame.X(middle.X), frame.Y(middle.Y), Math.Max(3.2, diameter / 2 * frame.Scale));
                if (isOfBeam && isOfColumn) sheet.Circle(Together, x, y, radius);
                else if (isOfBeam) sheet.Circle(OnlyBeam, x, y, radius);
                else
                {
                    sheet.Line(OnlyColumn, x - radius - 1, y, x + radius + 1, y);
                    sheet.Line(OnlyColumn, x, y - radius - 1, x, y + radius + 1);
                }
            }

            if (picture.AreTogether)
            {
                sheet.Text("caen juntos", HalfWidth / 2, HolesHeight - 26, SteelBeamLooks.New.Stroke, isStrong: true);
                sheet.Text(picture.BeamText, HalfWidth / 2, HolesHeight - 11, SteelBeamLooks.Soft, size: 10);
            }
            else if (picture.Holes.Count == 0) sheet.Text("sin barrenos", HalfWidth / 2, HolesHeight - 14, SteelBeamLooks.Soft);
            else
            {
                sheet.Text("○ viga: " + picture.BeamText, HalfWidth / 2, HolesHeight - 26, SteelBeamLooks.Plate.Stroke, size: 10);
                sheet.Text("+ columna: " + picture.ColumnText, HalfWidth / 2, HolesHeight - 11, SteelBeamLooks.Measure, size: 10);
            }

            return sheet;
        }

        // ------------------------------------------------------------------ from over the joint

        private static SteelBeamSheet JointTop(SteelFrameJoint joint, SteelColumnDetail detail)
        {
            const double H = 300;
            var (side, placed, s) = (joint.Side, joint.Side.Placed, joint.Side.Towards);
            var name = side.IsOver ? joint.Frame.Beam.PlateAt(side.IsRight) != null ? "La tapa y la placa de la viga" : "La tapa" : placed.Arrival.FlangePlates != null ? "La placa de arriba" : placed.Arrival.Seat != null ? "El asiento" : "La ménsula";
            var sheet = new SteelBeamSheet(name + ", desde arriba", MainWidth, H);
            var frame = SteelColumnPictures.Fit(detail.Bounds, MainWidth, H, s > 0 ? 100 : 110, 58, s > 0 ? 110 : 100, 56);
            SteelColumnPictures.Draw(sheet, frame, detail);
            var contact = side.Axis + s * side.Contact;
            double X(double along) => frame.X(contact + s * along);
            var (far, over, under) = (s > 0 ? frame.X(detail.Bounds.MaxX) : frame.X(detail.Bounds.MinX), frame.Y(detail.Bounds.MaxY) - 12, frame.Y(detail.Bounds.MinY) + 14);
            void Gage(double gage) => sheet.Down(frame.Y(gage / 2 - side.Shift), frame.Y(-gage / 2 - side.Shift), far + s * 14, "gramil " + Inches(gage), isLeft: s < 0);
            var (count, diameter) = (2, 0.0);
            var foot = "la viga va punteada";
            if (side.IsOver)
            {
                var (cap, holes) = (side.Parts.Column.Content.Cap, side.Parts.CapHoles);
                (count, diameter) = (holes.Count, cap.Holes?.Diameter ?? 0);
                if (holes.Count > 0)
                {
                    var (gage, along) = (holes.Max(hole => hole.Z) - holes.Min(hole => hole.Z), holes.Max(hole => hole.X) - holes.Min(hole => hole.X));
                    if (gage > 1e-6) Gage(gage);
                    if (along > 1e-6) sheet.Across(frame.X(side.Axis + holes.Min(hole => hole.X)), frame.X(side.Axis + holes.Max(hole => hole.X)), over, Inches(along), isOver: true);
                }

                sheet.Across(frame.X(side.Axis + cap.MoveX - cap.Width / 2), frame.X(side.Axis + cap.MoveX + cap.Width / 2), under, "tapa " + Inches(cap.Width));
                sheet.Down(frame.Y(cap.Depth / 2 - cap.MoveZ), frame.Y(-cap.Depth / 2 - cap.MoveZ), (s > 0 ? frame.X(detail.Bounds.MinX) : frame.X(detail.Bounds.MaxX)) - s * 14, Inches(cap.Depth), isLeft: s > 0);
                foot = "la columna y la viga van punteadas";
            }
            else if (placed.Arrival.FlangePlates is { } plates)
            {
                (count, diameter) = (2 * plates.Rows, plates.HoleDiameter);
                Gage(plates.Gage);
                sheet.Across(X(0), X(plates.FromColumn), over, Inches(plates.FromColumn), isOver: true);
                if (plates.Rows > 1) sheet.Across(X(plates.FromColumn), X(plates.FromColumn + plates.Pitch), over, Inches(plates.Pitch), isOver: true);
                sheet.Across(X(0), X(plates.Reach), under, "placa " + Inches(plates.Reach));
            }
            else
            {
                var (gage, from, reach) = placed.Arrival.Seat is { } seat ? (seat.Gage, seat.FromColumn, placed.Legs?.Out ?? 0) : (placed.Arrival.Bracket.Gage, placed.Arrival.Bracket.FromColumn, placed.Arrival.Bracket.Reach);
                diameter = placed.Arrival.Seat?.HoleDiameter ?? placed.Arrival.Bracket.HoleDiameter;
                Gage(gage);
                sheet.Across(X(0), X(from), over, "barrenos a " + Inches(from), isOver: true);
                sheet.Across(X(0), X(reach), under, "sale " + Inches(reach));
            }

            sheet.Text(foot, MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title(name + ", desde arriba" + (count == 0 ? string.Empty : " · " + count + " barrenos Ø " + SteelBeamNumbers.Inches(diameter)));
            return sheet;
        }
    }
}
