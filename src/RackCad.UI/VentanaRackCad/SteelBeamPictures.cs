using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The room a picture takes in the page.</summary>
    internal enum SteelBeamPictureRoom
    {
        /// <summary>The whole width, under the fields.</summary>
        Wide,

        /// <summary>The column beside the fields.</summary>
        Main,

        /// <summary>Half of that column.</summary>
        Half,
    }

    /// <summary>One picture of a tab.</summary>
    internal sealed record SteelBeamPicture(SteelBeamPictureRoom Room, SteelBeamSheet Sheet);

    /// <summary>
    /// I-88: the pictures of each tab, with their measures. They compute nothing of the beam: the pieces come in their place from <see cref="SteelBeamParts"/> and the views from
    /// <see cref="SteelBeamViews"/>, the ones AutoCAD draws; here only what is measured is chosen.
    /// </summary>
    internal static class SteelBeamPictures
    {
        private const double MainWidth = 470;
        private const double HalfWidth = 260;
        private const double WideWidth = 900;

        /// <param name="isRight">The end the tab shows.</param>
        /// <param name="at">The group the tab shows.</param>
        internal static IReadOnlyList<SteelBeamPicture> Of(SteelBeamParts parts, SteelBeamTab tab, bool isRight, int at)
        {
            if (parts == null) return Array.Empty<SteelBeamPicture>();
            static SteelBeamPicture Wide(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Wide, sheet);
            static SteelBeamPicture Main(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Main, sheet);
            static SteelBeamPicture Half(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Half, sheet);
            var content = parts.Beam.Content;
            switch (tab)
            {
                case SteelBeamTab.Beam:
                    return new[] { Wide(LongViews(parts)), Half(Lateral(parts, false)), Half(Lateral(parts, true)) };
                case SteelBeamTab.Ends:
                    var side = Half(Side(parts, isRight, HalfWidth, 220));
                    var solid = Half(Solid(parts, isRight));
                    return parts.PlateAt(isRight) is { } plate ? new[] { Main(plate.Kind == SteelBeamEndKind.EndPlate ? Face(parts, plate) : Below(parts, plate)), side, solid }
                        : parts.AnglesAt(isRight).Any() ? new[] { Main(Angles(parts, isRight)), side, solid } : new[] { Main(Side(parts, isRight, MainWidth, 300)), solid };
                case SteelBeamTab.Copes:
                    return new[] { Main(Cope(parts, isRight)), Main(Solid(parts, isRight, MainWidth, 330)) };
                case SteelBeamTab.Stiffeners:
                    var where = Wide(Places(parts, at, isOfHoles: false));
                    return at < content.Stiffeners.Count && parts.Stiffeners.Any(one => one.Group == at) ? new[] { Main(Stiffener(parts, at)), where } : new[] { where };
                case SteelBeamTab.Gussets:
                    if (parts.Gussets.FirstOrDefault(one => one.Group == at) is not { } gusset) return new[] { Main(Side(parts, isRight, MainWidth, 300)) };
                    return new[] { Main(Gusset(parts, at)), Main(Solid(parts, gusset.IsRight, MainWidth, 330)) };
                case SteelBeamTab.Holes:
                    var all = Wide(Places(parts, at, isOfHoles: true));
                    return parts.GroupHoles.Any(hole => hole.Group == at) ? new[] { Main(Group(parts, at)), all } : new[] { all };
                default:
                    return Array.Empty<SteelBeamPicture>();
            }
        }

        // ------------------------------------------------------------------ a view of the drawing on a sheet

        private static SteelBeamLook LookOf(SteelBeamShape shape) => shape.Kind switch
        {
            SteelBeamShapeKind.Profile => shape.IsHidden ? SteelBeamLooks.SteelHidden : SteelBeamLooks.Steel,
            SteelBeamShapeKind.Plate => shape.IsHidden ? SteelBeamLooks.PlateHidden : SteelBeamLooks.Plate,
            SteelBeamShapeKind.Hole => shape.IsHidden ? SteelBeamLooks.HoleHidden : SteelBeamLooks.Hole,
            SteelBeamShapeKind.Stiffener => shape.IsHidden ? SteelBeamLooks.StiffenerHidden : SteelBeamLooks.Stiffener,
            _ => shape.IsHidden ? SteelBeamLooks.GussetHidden : SteelBeamLooks.Gusset,
        };

        // What is seen first, a stiffener before the angle that is in front of it; over it what is hidden, and last the holes: a filled plate would cover them.
        private static void Draw(SteelBeamSheet sheet, SteelBeamFrame frame, SteelBeamView view)
        {
            foreach (var shape in view.Shapes.OrderBy(shape => shape.IsHidden ? 3 : shape.Kind switch { SteelBeamShapeKind.Hole => 4, SteelBeamShapeKind.Profile => 0, SteelBeamShapeKind.Stiffener => 1, _ => 2 }))
            {
                if (shape.IsCircle) sheet.Circle(LookOf(shape), frame.X(shape.Points[0].X), frame.Y(shape.Points[0].Y), shape.Radius * frame.Scale);
                else sheet.Figure(LookOf(shape), shape.Points.Select(frame.At).ToArray(), shape.IsClosed);
            }
        }

        // The lateral of an end. The outline of the section is open where a plate starts to hide it: here it is filled whole, under the rest.
        private static void DrawLateral(SteelBeamSheet sheet, SteelBeamFrame frame, SteelBeamParts parts, SteelBeamView view)
        {
            var side = view.Kind == SteelBeamViewKind.LateralRight ? -1 : 1;
            if (!view.Shapes.Any(shape => shape.Kind == SteelBeamShapeKind.Profile && shape.IsClosed && !shape.IsHidden)) // that one is filled already
                foreach (var contour in parts.Section.Contour()) sheet.Figure(SteelBeamLooks.Steel, contour.Select(point => frame.At(new Point2D(side * point.X, point.Y))).ToArray(), true);
            var isRight = side < 0;
            foreach (var (minZ, maxZ, outline) in parts.Gussets.Where(one => one.IsRight == isRight).Select(one => (one.MinZ, one.MaxZ, one.Triangle))
                         .Concat(parts.GussetPlates.Where(one => one.IsRight == isRight).Select(one => (-one.Width / 2, one.Width / 2, one.Outline)))) // and so are its gussets
                sheet.Box(SteelBeamLooks.Gusset, frame.X(side * minZ), frame.Y(outline.Max(point => point.Y)), frame.X(side * maxZ), frame.Y(outline.Min(point => point.Y)));
            Draw(sheet, frame, view);
        }

        // ------------------------------------------------------------------ «Viga»

        private static SteelBeamSheet LongViews(SteelBeamParts parts)
        {
            var (front, top) = (SteelBeamViews.Build(parts, SteelBeamViewKind.Frontal), SteelBeamViews.Build(parts, SteelBeamViewKind.Planta));
            const double Left = 46, Title = 30;
            var (min, max) = (Math.Min(front.Bounds.MinX, top.Bounds.MinX), Math.Max(front.Bounds.MaxX, top.Bounds.MaxX));
            var tall = front.Bounds.MaxY - front.Bounds.MinY + top.Bounds.MaxY - top.Bounds.MinY;
            var scale = Math.Min((WideWidth - 2 * Left) / Math.Max(1, max - min), 330 / Math.Max(1, tall));
            var (frontHeight, topHeight) = ((front.Bounds.MaxY - front.Bounds.MinY) * scale, (top.Bounds.MaxY - top.Bounds.MinY) * scale);
            var sheet = new SteelBeamSheet("Vistas frontal y planta de la viga", WideWidth, Title + frontHeight + 34 + Title + topHeight + 14);
            var x = Left + (WideWidth - 2 * Left - (max - min) * scale) / 2 - min * scale;
            var frame = new SteelBeamFrame(scale, x, Title + front.Bounds.MaxY * scale);
            sheet.Text("Frontal", 10, 12, SteelBeamLooks.Title, 0, 12, true);
            Draw(sheet, frame, front);
            sheet.Across(frame.X(0), frame.X(parts.Beam.Length), Title + frontHeight + 14, SteelBeamNumbers.Inches(parts.Beam.Length) + " (" + Math.Round(parts.Beam.Length / 12, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " ft)");
            var start = Title + frontHeight + 34;
            sheet.Text("Planta", 10, start + 12, SteelBeamLooks.Title, 0, 12, true);
            Draw(sheet, new SteelBeamFrame(scale, x, start + Title + top.Bounds.MaxY * scale), top);
            return sheet;
        }

        private static SteelBeamSheet Lateral(SteelBeamParts parts, bool isRight)
        {
            var view = SteelBeamViews.Build(parts, isRight ? SteelBeamViewKind.LateralRight : SteelBeamViewKind.LateralLeft);
            var sheet = new SteelBeamSheet("Vista " + SteelBeamViews.LabelOf(view.Kind).ToLowerInvariant(), HalfWidth, 230);
            DrawLateral(sheet, SteelBeamFrame.Fit(view.Bounds.MinX, view.Bounds.MaxX, view.Bounds.MinY, view.Bounds.MaxY, HalfWidth, 230, 40, 34, 40, 14), parts, view);
            sheet.Title(SteelBeamViews.LabelOf(view.Kind));
            return sheet;
        }

        // ------------------------------------------------------------------ «Extremos»

        private static double[] Places(IEnumerable<double> values) => values.Select(value => Math.Round(value, 6)).Distinct().OrderBy(value => value).ToArray();

        // The holes with something to say go in red, each with its number: the notices call them by it.
        private static void DrawHoles(SteelBeamSheet sheet, SteelBeamFrame frame, SteelBeamParts parts, SteelBeamPlacedPlate plate, Func<SteelBeamPlacedHole, Point2D> at)
        {
            if (plate.Plate.Holes is not { } grid) return;
            var bad = SteelBeamRules.HoleNoticesOf(parts, plate).SelectMany(notice => notice.Holes).ToHashSet();
            var radius = grid.Diameter / 2 * frame.Scale;
            foreach (var hole in plate.Holes.OrderBy(hole => bad.Contains(hole.Number)))
                sheet.Circle(bad.Contains(hole.Number) ? SteelBeamLooks.BadHole : SteelBeamLooks.Hole, frame.X(at(hole).X), frame.Y(at(hole).Y), Math.Max(2, radius));
            foreach (var hole in plate.Holes.Where(hole => bad.Contains(hole.Number)).Take(40))
                sheet.Text(hole.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), frame.X(at(hole).X) + Math.Max(2, radius) + 3, frame.Y(at(hole).Y) - Math.Max(2, radius) - 2, SteelBeamLooks.Bad, 0, 10);
        }

        private static string HolesText(SteelBeamPlate plate) => plate.Holes is not { } holes ? "sin barrenos" : holes.Count + (holes.Count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(holes.Diameter);

        // An end plate as the lateral view of its end shows it, measured.
        private static SteelBeamSheet Face(SteelBeamParts parts, SteelBeamPlacedPlate plate)
        {
            const double H = 430;
            var sheet = new SteelBeamSheet("La placa de extremo, de frente", MainWidth, H);
            var view = SteelBeamViews.Build(parts, plate.IsRight ? SteelBeamViewKind.LateralRight : SteelBeamViewKind.LateralLeft);
            double Z(double z) => plate.IsRight ? -z : z;
            var (box, section) = (plate.Box, parts.Section);
            var (left, right) = (Math.Min(Z(box.MinZ), Z(box.MaxZ)), Math.Max(Z(box.MinZ), Z(box.MaxZ)));
            var frame = SteelBeamFrame.Fit(view.Bounds.MinX, view.Bounds.MaxX, view.Bounds.MinY, view.Bounds.MaxY, MainWidth, H, 112, 52, 112, 66);
            var (x0, x1, y0, y1) = (frame.X(view.Bounds.MinX), frame.X(view.Bounds.MaxX), frame.Y(view.Bounds.MaxY), frame.Y(view.Bounds.MinY));
            DrawLateral(sheet, frame, parts, view);
            DrawHoles(sheet, frame, parts, plate, hole => new Point2D(Z(hole.Z), hole.Y));

            sheet.Line(SteelBeamLooks.Level, x0 - 8, frame.Y(0), MainWidth - 6, frame.Y(0));
            sheet.Text("arriba de la viga", MainWidth - 6, frame.Y(0) - 8, SteelBeamLooks.Soft, 1, 10.5);
            sheet.Across(frame.X(left), frame.X(right), y1 + 14, "ancho " + SteelBeamNumbers.Inches(plate.Plate.Width));
            sheet.Down(frame.Y(box.MaxY), frame.Y(box.MinY), x1 + 16, "alto " + SteelBeamNumbers.Inches(plate.Plate.Height));
            if (Math.Abs(box.MaxY) > 1e-6) sheet.Down(frame.Y(0), frame.Y(box.MaxY), x1 + 16, (box.MaxY < 0 ? "baja " : "sube ") + SteelBeamNumbers.Inches(Math.Round(Math.Abs(box.MaxY), 4)));
            var (across, down) = (Places(plate.Holes.Select(hole => Z(hole.Z))), Places(plate.Holes.Select(hole => hole.Y)).Reverse().ToArray());
            if (across.Length > 1) sheet.Across(frame.X(across[0]), frame.X(across[1]), y0 - 10, "gramil " + SteelBeamNumbers.Inches(plate.Plate.Holes.Gage), isOver: true);
            if (across.Length > 0) sheet.Across(frame.X(left), frame.X(across[0]), y1 + 38, "orilla " + SteelBeamNumbers.Inches(Math.Round(across[0] - left, 4)));
            if (down.Length > 1) sheet.Down(frame.Y(down[0]), frame.Y(down[1]), x0 - 12, "paso " + SteelBeamNumbers.Inches(Math.Round(down[0] - down[1], 4)), isLeft: true);
            if (down.Length > 0) sheet.Down(frame.Y(box.MaxY), frame.Y(down[0]), x0 - 12, "orilla " + SteelBeamNumbers.Inches(Math.Round(box.MaxY - down[0], 4)), isLeft: true);
            if (plate.Plate.Holes?.LowerRow is double lower) sheet.Down(frame.Y(box.MinY + lower), frame.Y(box.MinY), x0 - 12, "abajo " + SteelBeamNumbers.Inches(lower), isLeft: true);
            sheet.Title("Placa de extremo, de frente · " + HolesText(plate.Plate));
            return sheet;
        }

        // A bearing plate from below: the front of the beam is over.
        private static SteelBeamSheet Below(SteelBeamParts parts, SteelBeamPlacedPlate plate)
        {
            const double H = 380;
            var sheet = new SteelBeamSheet("La placa de apoyo, desde abajo", MainWidth, H);
            var (box, section, length) = (plate.Box, parts.Section, parts.Beam.Length);
            var show = Math.Min(length, Math.Max(20, plate.Plate.FromEnd + plate.Plate.Height + 8));
            var (from, to, tip) = plate.IsRight ? (length - show, length, length) : (0, show, 0.0);
            var (minZ, maxZ) = (Math.Min(-section.Width / 2, box.MinZ), Math.Max(section.Width / 2, box.MaxZ));
            var frame = SteelBeamFrame.Fit(from, to, minZ, maxZ, MainWidth, H, plate.IsRight ? 24 : 168, 80, plate.IsRight ? 168 : 24, 60);
            var (y0, y1) = (frame.Y(maxZ), frame.Y(minZ));
            void Hidden(double z1, double z2) => sheet.Clipped(new Rect(frame.X(from) - 1, 0, (to - from) * frame.Scale + 2, H), () => sheet.Box(SteelBeamLooks.SteelHidden, frame.X(from - (plate.IsRight ? 5 : 0)), frame.Y(z2), frame.X(to + (plate.IsRight ? 0 : 5)), frame.Y(z1)));
            sheet.Box(SteelBeamLooks.Plate, frame.X(box.MinX), frame.Y(box.MaxZ), frame.X(box.MaxX), frame.Y(box.MinZ));
            Hidden(-section.Width / 2, section.Width / 2);
            foreach (var one in section.Boxes.Where(one => one.Part != SteelBeamSectionPart.Bore && one.MaxY - one.MinY > one.MaxZ - one.MinZ)) Hidden(one.MinZ, one.MaxZ);
            DrawHoles(sheet, frame, parts, plate, hole => new Point2D(hole.X, hole.Z));

            sheet.Line(SteelBeamLooks.Level, frame.X(tip), y0 - 36, frame.X(tip), y1 + 26);
            sheet.Text("extremo", frame.X(tip), y0 - 44, SteelBeamLooks.Soft, size: 10.5);
            sheet.Text("viga (punteada)", plate.IsRight ? frame.X(from) + 4 : frame.X(to) - 4, frame.Y(section.Width / 2) - 9, SteelBeamLooks.Soft, plate.IsRight ? 0 : 1, 10.5);
            sheet.Text("frente", plate.IsRight ? frame.X(from) + 4 : frame.X(to) - 4, y0 - 24, SteelBeamLooks.Soft, plate.IsRight ? 0 : 1, 10.5);
            var outside = plate.IsRight ? 1 : -1;
            sheet.Across(frame.X(box.MinX), frame.X(box.MaxX), y1 + 14, "largo " + SteelBeamNumbers.Inches(plate.Plate.Height));
            sheet.Down(frame.Y(box.MaxZ), frame.Y(box.MinZ), frame.X(tip) + outside * 90, "ancho " + SteelBeamNumbers.Inches(plate.Plate.Width), isLeft: !plate.IsRight);
            if (plate.Plate.FromEnd > 1e-6) sheet.Across(frame.X(tip), frame.X(plate.IsRight ? box.MaxX : box.MinX), y0 - 12, "a " + SteelBeamNumbers.Inches(plate.Plate.FromEnd), isOver: true);
            var (along, across) = (Places(plate.Holes.Select(hole => parts.FromFace(plate.IsRight, hole.X))), Places(plate.Holes.Select(hole => hole.Z)).Reverse().ToArray());
            double FromTip(double at) => frame.X(plate.IsRight ? length - at : at);
            if (across.Length > 1) sheet.Down(frame.Y(across[0]), frame.Y(across[1]), frame.X(tip) + outside * 14, "gramil " + SteelBeamNumbers.Inches(plate.Plate.Holes.Gage), isLeft: !plate.IsRight);
            if (along.Length > 1) sheet.Across(FromTip(along[0]), FromTip(along[1]), y1 + 38, "paso " + SteelBeamNumbers.Inches(plate.Plate.Holes.Pitch));
            sheet.Title("Placa de apoyo, vista desde abajo · " + HolesText(plate.Plate));
            return sheet;
        }

        private static SteelBeamSheet Angles(SteelBeamParts parts, bool isRight)
        {
            const double H = 420;
            var sheet = new SteelBeamSheet("Los ángulos de conexión, de frente", MainWidth, H);
            var view = SteelBeamViews.Build(parts, isRight ? SteelBeamViewKind.LateralRight : SteelBeamViewKind.LateralLeft);
            var (angles, placed) = (parts.EndAt(isRight).Angles, parts.AnglesAt(isRight).ToArray());
            double Z(double z) => isRight ? -z : z;
            var frame = SteelBeamFrame.Fit(view.Bounds.MinX, view.Bounds.MaxX, view.Bounds.MinY, view.Bounds.MaxY, MainWidth, H, 112, 52, 112, 60);
            var (x0, x1, y0, y1) = (frame.X(view.Bounds.MinX), frame.X(view.Bounds.MaxX), frame.Y(view.Bounds.MaxY), frame.Y(view.Bounds.MinY));
            Draw(sheet, frame, view);
            var one = placed[0];
            sheet.Line(SteelBeamLooks.Level, x0 - 8, frame.Y(0), MainWidth - 6, frame.Y(0));
            sheet.Text("arriba de la viga", MainWidth - 6, frame.Y(0) - 8, SteelBeamLooks.Soft, 1, 10.5);
            sheet.Down(frame.Y(one.MaxY), frame.Y(one.MinY), x1 + 16, "alto " + SteelBeamNumbers.Inches(angles.Height));
            if (one.MaxY < -1e-6) sheet.Down(frame.Y(0), frame.Y(one.MaxY), x1 + 16, "baja " + SteelBeamNumbers.Inches(Math.Round(-one.MaxY, 4)));
            if (one.Rows.Count > 0) sheet.Down(frame.Y(one.MaxY), frame.Y(one.Rows[0]), x0 - 12, "orilla " + SteelBeamNumbers.Inches(angles.FirstRow), isLeft: true);
            if (one.Rows.Count > 1) sheet.Down(frame.Y(one.Rows[0]), frame.Y(one.Rows[1]), x0 - 12, "paso " + SteelBeamNumbers.Inches(angles.Pitch), isLeft: true);
            sheet.Across(frame.X(Z(one.Outline[0].Y)), frame.X(Z(one.OtherHoleZ)), y1 + 14, "gramil " + SteelBeamNumbers.Inches(angles.OtherGage));
            if (placed.Length > 1) sheet.Across(frame.X(Z(placed[0].OtherHoleZ)), frame.X(Z(placed[1].OtherHoleZ)), y1 + 38, "entre barrenos " + SteelBeamNumbers.Inches(Math.Round(Math.Abs(placed[0].OtherHoleZ - placed[1].OtherHoleZ), 4)));
            sheet.Title((placed.Length > 1 ? "2 ángulos " : "1 ángulo ") + parts.NameOf(angles.SectionId) + ", de frente · " + angles.Rows * placed.Length + " barrenos Ø " + SteelBeamNumbers.Inches(angles.HoleDiameter));
            return sheet;
        }

        // ------------------------------------------------------------------ an end from the side: the frontal view, up to where it is cut

        private static (double MinY, double MaxY) TallAt(SteelBeamParts parts, bool isRight)
        {
            var ys = new List<double> { 0, -parts.Section.Height };
            if (parts.PlateAt(isRight) is { } plate) ys.AddRange(new[] { plate.Box.MinY, plate.Box.MaxY });
            ys.AddRange(parts.AnglesAt(isRight).SelectMany(angle => new[] { angle.MinY, angle.MaxY }));
            ys.AddRange(parts.Gussets.Where(one => one.IsRight == isRight).SelectMany(one => one.Triangle).Select(point => point.Y));
            ys.AddRange(parts.GussetPlates.Where(one => one.IsRight == isRight).SelectMany(one => one.Outline).Select(point => point.Y));
            return (ys.Min(), ys.Max());
        }

        private static SteelBeamFrame DrawEnd(SteelBeamSheet sheet, SteelBeamParts parts, bool isRight, double show, double beyond, double least, double left, double top, double right, double bottom)
        {
            var length = parts.Beam.Length;
            show = Math.Min(show, length);
            var (from, to) = isRight ? (length - show, length + beyond) : (-beyond, show);
            var (minY, maxY) = TallAt(parts, isRight);
            var frame = SteelBeamFrame.Fit(from, to, Math.Min(minY, least), maxY, sheet.Width, sheet.Height, left, top, right, bottom);
            var (clip, cut) = (new Rect(isRight ? frame.X(from) : 0, 0, isRight ? sheet.Width - frame.X(from) : Math.Max(0, frame.X(to)), sheet.Height), isRight ? from : to);
            sheet.Clipped(clip, () => Draw(sheet, frame, SteelBeamViews.Build(parts, SteelBeamViewKind.Frontal)));
            if (show < length)
            {
                // Where the beam goes on.
                var (x, y0, y1) = (frame.X(cut), frame.Y(0) - 6, frame.Y(-parts.Section.Height) + 6);
                var middle = (y0 + y1) / 2;
                sheet.Figure(SteelBeamLooks.Dimension, new[] { new Point(x, y0), new Point(x, middle - 7), new Point(x - 5, middle - 3), new Point(x + 5, middle + 3), new Point(x, middle + 7), new Point(x, y1) }, false);
            }

            return frame;
        }

        private static string EndTitle(bool isRight) => "El extremo " + (isRight ? "derecho" : "izquierdo") + ", de lado";

        private static SteelBeamSheet Side(SteelBeamParts parts, bool isRight, double width, double height)
        {
            var sheet = new SteelBeamSheet(EndTitle(isRight), width, height);
            var frame = DrawEnd(sheet, parts, isRight, Math.Max(20, parts.Section.Height), 0, 0, 34, 44, 34, 28);
            var tip = parts.Beam.Length;
            if (parts.PlateAt(isRight) is { } plate)
            {
                var text = "espesor " + SteelBeamSizes.ThicknessText(plate.Plate.Thickness);
                if (plate.Kind == SteelBeamEndKind.EndPlate) sheet.Text(text, isRight ? frame.X(tip) : frame.X(0), frame.Y(Math.Max(0, plate.Box.MaxY)) - 10, SteelBeamLooks.Measure, isRight ? 1 : 0);
                else sheet.Text(text, frame.X((plate.Box.MinX + plate.Box.MaxX) / 2), frame.Y(plate.Box.MinY) + 10, SteelBeamLooks.Measure);
            }
            else if (parts.AnglesAt(isRight).FirstOrDefault() is { } angle)
            {
                sheet.Text("holgura " + SteelBeamNumbers.Inches(parts.EndAt(isRight).Angles.Setback), isRight ? frame.X(tip) : frame.X(0), frame.Y(0) - 10, SteelBeamLooks.Measure, isRight ? 1 : 0);
                if (angle.WebHoleX is double x) sheet.Across(frame.X(isRight ? tip : 0), frame.X(x), frame.Y(-parts.Section.Height) + 12, "gramil " + SteelBeamNumbers.Inches(parts.EndAt(isRight).Angles.WebGage));
            }

            sheet.Title(EndTitle(isRight));
            return sheet;
        }

        private static SteelBeamSheet Solid(SteelBeamParts parts, bool isRight, double width = HalfWidth, double height = 220)
        {
            var faces = SteelBeamIsometric.Build(parts, isRight);
            var sheet = new SteelBeamSheet("El extremo " + (isRight ? "derecho" : "izquierdo") + " en 3D", width, height);
            var points = faces.SelectMany(face => face.Points).ToArray();
            if (points.Length > 0)
            {
                var frame = SteelBeamFrame.Fit(points.Min(point => point.X), points.Max(point => point.X), points.Min(point => point.Y), points.Max(point => point.Y), width, height, 12, 26, 12, 10);
                foreach (var face in faces)
                {
                    var look = face.Kind switch
                    {
                        SteelBeamShapeKind.Profile => SteelBeamLooks.Steel, SteelBeamShapeKind.Stiffener => SteelBeamLooks.Stiffener, SteelBeamShapeKind.Gusset => SteelBeamLooks.Gusset, _ => SteelBeamLooks.Plate,
                    };
                    sheet.Figure(SteelBeamLooks.Shaded(look, face.Shade), face.Points.Select(frame.At).ToArray(), true);
                    foreach (var hole in face.Holes) sheet.Figure(SteelBeamLooks.Hole, hole.Select(frame.At).ToArray(), true);
                }
            }

            sheet.Title("En 3D, visto desde abajo");
            return sheet;
        }

        // ------------------------------------------------------------------ «Despatinado»

        private static SteelBeamSheet Cope(SteelBeamParts parts, bool isRight)
        {
            const double H = 350;
            var sheet = new SteelBeamSheet("El despatinado del extremo " + (isRight ? "derecho" : "izquierdo"), MainWidth, H);
            var (receiver, length, height) = (parts.ReceiverAt(isRight), parts.Beam.Length, parts.Section.Height);
            var (top, bottom) = (parts.CopeAt(isRight, true), parts.CopeAt(isRight, false));
            var show = Math.Max(Math.Max(20, height), Math.Max(top?.Length ?? 0, bottom?.Length ?? 0) * 1.6);
            var beyond = receiver == null ? 0 : (receiver.FlangeWidth + receiver.WebThickness) / 2;
            var frame = DrawEnd(sheet, parts, isRight, show, beyond, receiver == null ? 0 : -receiver.Depth, 70, 52, 70, 44);
            if (receiver != null)
            {
                // The other beam, cut: its web is against the end of this one, and its top is at the same level.
                var middle = isRight ? length + receiver.WebThickness / 2 : -receiver.WebThickness / 2;
                foreach (var contour in receiver.Contour()) sheet.Figure(SteelBeamLooks.Other, contour.Select(point => new Point(frame.X(middle + point.X), frame.Y(point.Y))).ToArray(), true);
                sheet.Text("viga que la recibe: " + receiver.Designation, frame.X(middle), frame.Y(-receiver.Depth) + 12, SteelBeamLooks.Soft, size: 10.5);
            }

            double X(double fromTip) => frame.X(isRight ? length - fromTip : fromTip);
            void Say(SteelBeamCope cope, double edge, int inwards)
            {
                if (cope == null) return;
                // Its height is said outside of the beam, whose lines would cross it.
                sheet.Across(X(0), X(cope.Length), frame.Y(edge) - inwards * 12, SteelBeamNumbers.Inches(cope.Length), isOver: inwards > 0);
                sheet.Down(frame.Y(edge), frame.Y(edge - inwards * cope.Depth), X(cope.Length) + (isRight ? -12 : 12), string.Empty);
                sheet.Text("alto " + SteelBeamNumbers.Inches(cope.Depth), X(cope.Length) + (isRight ? -8 : 8), frame.Y(edge) - inwards * 12, SteelBeamLooks.Measure, isRight ? 1 : 0);
            }

            Say(top, 0, 1);
            Say(bottom, -height, -1);
            var left = height - (top?.Depth ?? parts.Section.FlangeThickness) - (bottom?.Depth ?? parts.Section.FlangeThickness);
            sheet.Title(top == null && bottom == null ? "Este extremo no está despatinado" : "El despatinado, de lado · quedan " + SteelBeamNumbers.Inches(Math.Round(left, 4)) + " de alma");
            return sheet;
        }

        // ------------------------------------------------------------------ «Atiesadores»

        private static SteelBeamSheet Stiffener(SteelBeamParts parts, int group)
        {
            const double H = 350;
            var sheet = new SteelBeamSheet("El atiesador, en un corte de la viga", MainWidth, H);
            var ones = parts.Stiffeners.Where(one => one.Group == group).GroupBy(one => one.X).First().ToArray();
            var points = parts.Section.Contour().SelectMany(contour => contour).Concat(ones.SelectMany(one => one.Outline)).ToArray();
            var frame = SteelBeamFrame.Fit(points.Min(point => point.X), points.Max(point => point.X), points.Min(point => point.Y), points.Max(point => point.Y), MainWidth, H, 60, 44, 120, 44);
            foreach (var contour in parts.Section.Contour()) sheet.Figure(SteelBeamLooks.Steel, contour.Select(frame.At).ToArray(), true);
            foreach (var one in ones) sheet.Figure(SteelBeamLooks.Plate, one.Outline.Select(frame.At).ToArray(), true);
            var front = ones.OrderByDescending(one => one.Outline.Max(point => point.X)).First();
            var (x0, x1, y0, y1) = (front.Outline.Min(point => point.X), front.Outline.Max(point => point.X), front.Outline.Max(point => point.Y), front.Outline.Min(point => point.Y));
            var (across, down) = parts.Section.IsUpright ? ("ancho ", "alto ") : ("alto ", "ancho ");
            sheet.Across(frame.X(x0), frame.X(x1), frame.Y(points.Min(point => point.Y)) + 14, across + SteelBeamNumbers.Inches(Math.Round(x1 - x0, 4)));
            sheet.Down(frame.Y(y0), frame.Y(y1), frame.X(points.Max(point => point.X)) + 16, down + SteelBeamNumbers.Inches(Math.Round(y0 - y1, 4)));
            var clip = parts.Beam.Content.Stiffeners[group].Clip;
            if (clip > 0) sheet.Text("chaflán " + SteelBeamNumbers.Inches(clip), frame.X(points.Min(point => point.X)) - 6, frame.Y(y0) + 6, SteelBeamLooks.Measure, 1);
            sheet.Title("El atiesador, en un corte de la viga · " + SteelBeamSizes.ThicknessText(front.Thickness));
            return sheet;
        }

        // ------------------------------------------------------------------ «Cartabones»

        private static SteelBeamSheet Gusset(SteelBeamParts parts, int group)
        {
            const double H = 370;
            var (gusset, placed) = (parts.Beam.Content.Gussets[group], parts.Gussets.Where(one => one.Group == group).ToArray());
            var one = placed.FirstOrDefault(each => !each.IsAbove) ?? placed[0];
            var sheet = new SteelBeamSheet("El cartabón, de lado", MainWidth, H);
            var frame = DrawEnd(sheet, parts, one.IsRight, Math.Max(20, Math.Max(parts.Section.Height, gusset.Along * 1.5)), 0, 0, 100, one.IsAbove ? 84 : 40, 100, 44);
            var (corner, along, tall) = (one.Triangle[0], one.Triangle[1], one.Triangle[2]);
            var outside = one.IsRight ? 1 : -1;
            var edge = frame.Y(tall.Y) + (one.IsAbove ? -16 : 16);
            sheet.Down(frame.Y(corner.Y), frame.Y(tall.Y), frame.X(one.IsRight ? parts.Beam.Length : 0) + outside * 14, "alto " + SteelBeamNumbers.Inches(gusset.Tall), isLeft: !one.IsRight);
            sheet.Across(frame.X(corner.X), frame.X(along.X), edge, "a lo largo " + SteelBeamNumbers.Inches(gusset.Along), isOver: one.IsAbove);
            if (parts.PlateAt(one.IsRight) is { Kind: SteelBeamEndKind.EndPlate } plate && parts.PastBeam(plate, one.IsAbove) is var past && past > 1e-6)
            {
                var from = one.IsAbove ? 0 : -parts.Section.Height;
                sheet.Text("la placa sobresale " + SteelBeamNumbers.Inches(Math.Round(past, 4)), frame.X(one.IsRight ? parts.Beam.Length : 0), frame.Y(from + (one.IsAbove ? past : -past)) + (one.IsAbove ? -30 : 34), SteelBeamLooks.Measure, one.IsRight ? 1 : 0);
            }

            sheet.Title("El cartabón, de lado · " + SteelBeamSizes.ThicknessText(gusset.Thickness) + (gusset.Plate == null ? string.Empty : ", con placa de " + SteelBeamSizes.ThicknessText(gusset.Plate.Thickness)));
            return sheet;
        }

        // ------------------------------------------------------------------ «Troqueles»

        // The web, or a flange, on its own plane: along the beam, and across it as each hole says it is.
        private static double Up(SteelBeamSection section, bool isInWeb, double across) => isInWeb || section.IsUpright ? -across : across;

        private static void DrawPart(SteelBeamSheet sheet, SteelBeamFrame frame, SteelBeamParts parts, bool isInWeb, bool isTop, int marked, double from, double to)
        {
            var section = parts.Section;
            var family = section.Definition.Family;
            var (low, high) = isInWeb ? (-section.Depth, 0.0) : (-section.FlangeWidth / 2, section.FlangeWidth / 2);
            double Cut(bool isRight) => parts.CopeAt(isRight, isTop) is { } cope && !isInWeb ? cope.Length : parts.FromFace(isRight, isRight ? parts.ProfileEnd : parts.ProfileStart);
            var (start, end) = (Math.Max(from, Cut(false)), Math.Min(to, parts.Beam.Length - Cut(true)));
            if (end <= start) return;
            sheet.Box(SteelBeamLooks.Steel, frame.X(start), frame.Y(high), frame.X(end), frame.Y(low));
            var lines = isInWeb ? new[] { section.WebRoom.From, section.WebRoom.To }.Where(at => at > 1e-6 && at < section.Depth - 1e-6).Select(at => -at).ToArray()
                : family switch
                {
                    StructuralSectionFamily.HssRectangular => new[] { -section.FlangeWidth / 2 + section.WebThickness, section.FlangeWidth / 2 - section.WebThickness },
                    StructuralSectionFamily.Channel => new[] { Up(section, false, section.AcrossSide * (section.WebThickness - section.FlangeWidth / 2)) },
                    _ => new[] { -section.WebThickness / 2, section.WebThickness / 2 },
                };
            foreach (var y in lines) sheet.Line(SteelBeamLooks.SteelHidden, frame.X(start), frame.Y(y), frame.X(end), frame.Y(y));
            foreach (var x in parts.Stiffeners.Where(one => one.MinX >= start && one.MaxX <= end).Select(one => (one.MinX, one.MaxX)).Distinct())
                sheet.Box(SteelBeamLooks.StiffenerHidden, frame.X(x.MinX), frame.Y(high), frame.X(x.MaxX), frame.Y(low));
            foreach (var hole in parts.GroupHoles.Where(hole => hole.IsInWeb == isInWeb && (isInWeb || hole.IsTop == isTop) && hole.MaxX >= from && hole.MinX <= to)
                         .GroupBy(hole => (hole.Group, hole.X, hole.Across)).Select(same => same.First()).OrderBy(hole => hole.Group == marked))
            {
                var look = hole.Group == marked ? SteelBeamLooks.Marked : SteelBeamLooks.Hole;
                var least = hole.Group == marked ? 2.6 : 1.6;
                var (x, y, radius) = (frame.X(hole.X), frame.Y(Up(section, isInWeb, hole.Across)), Math.Max(least, hole.Height / 2 * frame.Scale));
                if (hole.Length <= hole.Height + 1e-9) sheet.Circle(look, x, y, radius);
                else sheet.Figure(look, Slot(x, y, Math.Max(radius, hole.Length / 2 * frame.Scale), radius), true);
            }
        }

        private static Point[] Slot(double x, double y, double half, double radius)
        {
            var side = Enumerable.Range(0, 9).Select(at => -Math.PI / 2 + Math.PI * at / 8).Select(angle => new Point(x + half - radius + radius * Math.Cos(angle), y + radius * Math.Sin(angle))).ToArray();
            return side.Concat(side.Select(point => new Point(2 * x - point.X, 2 * y - point.Y))).ToArray();
        }

        // The group of the tab, near.
        private static SteelBeamSheet Group(SteelBeamParts parts, int at)
        {
            const double H = 370;
            var (group, section) = (parts.Beam.Content.HoleGroups[at], parts.Section);
            var isInWeb = group.Place == SteelBeamHolePlace.Web;
            var isTop = group.Place != SteelBeamHolePlace.BottomFlange;
            var holes = parts.GroupHoles.Where(hole => hole.Group == at && (isInWeb || hole.IsTop == isTop)).ToArray();
            var sheet = new SteelBeamSheet("El grupo de troqueles, de cerca", MainWidth, H);
            // The first time it is repeated: its holes come before the ones of the others, whose columns may be among its own.
            var columns = Places(holes.Select(hole => Math.Round(hole.X, 6)).Distinct().Take(group.Columns));
            var rows = Places(holes.Select(hole => Up(section, isInWeb, hole.Across))).Reverse().ToArray(); // from the top
            var length = group.SlotLength ?? group.Diameter;
            var room = Math.Max(6, (isInWeb ? section.Depth : section.FlangeWidth) / 2);
            var (from, to) = (columns[0] - length / 2 - room, columns[^1] + length / 2 + room);
            var (low, high) = isInWeb ? (-section.Depth, 0.0) : (-section.FlangeWidth / 2, section.FlangeWidth / 2);
            var frame = SteelBeamFrame.Fit(from, to, Math.Min(low, rows[^1] - group.Diameter / 2), Math.Max(high, rows[0] + group.Diameter / 2), MainWidth, H, 96, 50, 96, 66);
            DrawPart(sheet, frame, parts, isInWeb, isTop, at, from, to);

            var (x0, x1, y1) = (frame.X(from), frame.X(to), frame.Y(low));
            if (isInWeb) sheet.Down(frame.Y(0), frame.Y(rows[0]), x0 - 8, (section.IsUpright ? "baja " : "del frente ") + SteelBeamNumbers.Inches(Math.Round(-rows[0], 4)), isLeft: true);
            else if (section.FlangeWidth / 2 - rows[0] is var edge && edge > 0) sheet.Down(frame.Y(high), frame.Y(rows[0]), x0 - 8, "orilla " + SteelBeamNumbers.Inches(Math.Round(edge, 4)), isLeft: true);
            if (rows.Length > 1) sheet.Down(frame.Y(rows[0]), frame.Y(rows[1]), x0 - 8, "cada " + SteelBeamNumbers.Inches(Math.Round(rows[0] - rows[1], 4)), isLeft: true);
            if (columns.Length > 1) sheet.Across(frame.X(columns[0]), frame.X(columns[1]), y1 + 14, "cada " + SteelBeamNumbers.Inches(Math.Round(columns[1] - columns[0], 4)));
            var first = group.From == SteelBeamFrom.RightEnd ? columns[^1] : columns[0];
            var where = group.From == SteelBeamFrom.Center ? "centro del grupo a " + SteelBeamNumbers.Inches(Math.Round((columns[0] + columns[^1]) / 2, 4)) + " del extremo izquierdo"
                : "el primero a " + SteelBeamNumbers.Inches(Math.Round(parts.FromFace(group.From == SteelBeamFrom.RightEnd, first), 4)) + " del extremo " + (group.From == SteelBeamFrom.RightEnd ? "derecho" : "izquierdo");
            sheet.Text(where, MainWidth / 2, H - 14, SteelBeamLooks.Measure);
            sheet.Down(frame.Y(high), frame.Y(low), x1 + 10, isInWeb ? "peralte " + SteelBeamNumbers.Inches(section.Depth) : "patín " + SteelBeamNumbers.Inches(section.FlangeWidth));
            sheet.Title((isInWeb ? "En el alma" : group.Place == SteelBeamHolePlace.BothFlanges ? "En los dos patines" : "En el " + section.FlangeName(isTop)) + " · "
                + (group.SlotLength is double slot ? "óvalo de " + SteelBeamNumbers.Inches(group.Diameter) + " × " + SteelBeamNumbers.Inches(slot) : "Ø " + SteelBeamNumbers.Inches(group.Diameter)));
            return sheet;
        }

        // Where the groups are, in the whole beam: the frontal, and for the holes its two flanges too.
        private static SteelBeamSheet Places(SteelBeamParts parts, int at, bool isOfHoles)
        {
            const double Left = 46;
            var (section, length) = (parts.Section, parts.Beam.Length);
            var hasFlanges = isOfHoles && section.Definition.Family != StructuralSectionFamily.Angle;
            var front = SteelBeamViews.Build(parts, SteelBeamViewKind.Frontal);
            var (min, max) = (Math.Min(0, front.Bounds.MinX), Math.Max(length, front.Bounds.MaxX));
            var tall = isOfHoles ? section.Depth + (hasFlanges ? 2 * section.FlangeWidth : 0) : front.Bounds.MaxY - front.Bounds.MinY;
            var scale = Math.Min((WideWidth - 2 * Left) / Math.Max(1, max - min), 300 / Math.Max(1, tall));
            var x = Left + (WideWidth - 2 * Left - (max - min) * scale) / 2 - min * scale;
            if (!isOfHoles)
            {
                var sheet = new SteelBeamSheet("Dónde van los atiesadores", WideWidth, 34 + tall * scale + 38);
                var frame = new SteelBeamFrame(scale, x, 34 + front.Bounds.MaxY * scale);
                Draw(sheet, frame, front);
                var last = double.NegativeInfinity;
                foreach (var one in parts.Stiffeners.Where(one => one.Group == at).GroupBy(one => one.X).Select(same => same.First()).OrderBy(one => one.X))
                {
                    var (y0, y1) = (one.Outline.Max(point => point.Y), one.Outline.Min(point => point.Y));
                    sheet.Box(SteelBeamLooks.Marked, Math.Min(frame.X(one.MinX), frame.X(one.X) - 1.5), frame.Y(y0), Math.Max(frame.X(one.MaxX), frame.X(one.X) + 1.5), frame.Y(y1));
                    if (frame.X(one.X) - last < 44) continue; // there is no room for its number
                    last = frame.X(one.X);
                    sheet.Text(SteelBeamNumbers.Inches(Math.Round(one.X, 4)), last, 34 + tall * scale + 14, SteelBeamLooks.Measure);
                }

                sheet.Text("Dónde van, medidos desde el extremo izquierdo", 10, 14, SteelBeamLooks.Title, 0, 12, true);
                return sheet;
            }

            var strips = new List<(string Name, bool IsInWeb, bool IsTop, double Height)> { (section.Definition.Family == StructuralSectionFamily.Angle ? "Ala vertical" : "Alma", true, false, section.Depth) };
            if (hasFlanges) strips.AddRange(new[] { true, false }.Select(isTop => ("P" + section.FlangeName(isTop).Substring(1), false, isTop, section.FlangeWidth)));
            var all = new SteelBeamSheet("Dónde van los troqueles", WideWidth, 28 + strips.Sum(strip => strip.Height * scale + 28));
            var y = 28.0;
            all.Text("Dónde van los grupos, en toda la viga", 10, 14, SteelBeamLooks.Title, 0, 12, true);
            foreach (var (name, isInWeb, isTop, height) in strips)
            {
                all.Text(name, Left, y + 8, SteelBeamLooks.Soft, 0, 10.5);
                DrawPart(all, new SteelBeamFrame(scale, x, y + 18 + (isInWeb ? 0 : height / 2 * scale)), parts, isInWeb, isTop, at, min, max);
                y += height * scale + 28;
            }

            return all;
        }
    }
}
