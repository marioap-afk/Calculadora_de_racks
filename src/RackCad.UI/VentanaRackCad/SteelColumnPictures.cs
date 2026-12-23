using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: the pictures of each tab of the page «Columna», with their measures, on the sheets of the page «Viga». They compute nothing of the column: the pieces come in their place
    /// from <see cref="SteelColumnParts"/>, and their lines from <see cref="SteelColumnViews"/>, the ones AutoCAD draws, or from <see cref="SteelColumnDetails"/>.
    /// </summary>
    internal static class SteelColumnPictures
    {
        internal const double MainWidth = 470;
        internal const double HalfWidth = 260;

        private static readonly SteelBeamLook Anchor = new SteelBeamLook(Of(0xE8DE9A), Of(0x7A7242));
        private static readonly SteelBeamLook AnchorHidden = new SteelBeamLook(Of(0xE8DE9A), null, 0.8, SteelBeamLooks.SteelHidden.Dash);
        private static readonly SteelBeamLook Grout = new SteelBeamLook(Of(0x9A958A), Of(0x55524A));
        private static readonly SteelBeamLook GroutHidden = new SteelBeamLook(Of(0x9A958A), null, 0.8, SteelBeamLooks.SteelHidden.Dash);

        /// <param name="at">The group, or the beam, the tab shows.</param>
        internal static IReadOnlyList<SteelBeamPicture> Of(SteelColumnParts parts, SteelColumnPageTab tab, int at)
        {
            if (parts == null) return Array.Empty<SteelBeamPicture>();
            static SteelBeamPicture Main(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Main, sheet);
            static SteelBeamPicture Half(SteelBeamSheet sheet) => new SteelBeamPicture(SteelBeamPictureRoom.Half, sheet);
            var content = parts.Column.Content;
            SteelBeamSheet BaseSolid(double width, double height) => SteelColumnPictures.BaseSolid(parts, width, height);
            switch (tab)
            {
                case SteelColumnPageTab.Column:
                    return new[] { Main(Tall(parts, null)), Main(Plan(parts, MainWidth, 300)) };
                case SteelColumnPageTab.Base:
                    return content.Base == null ? new[] { Main(BaseSolid(MainWidth, 340)) } : new[] { Main(BasePlan(parts)), Half(BaseSide(parts)), Half(BaseSolid(HalfWidth, 240)) };
                case SteelColumnPageTab.Gussets:
                    if (at < content.Gussets.Count && content.Gussets[at].IsAtTop && parts.Gussets.Any(one => one.Group == at))
                        return new[] { Main(Gusset(parts, at)), content.Cap == null ? Main(Solid("La punta en 3D", SteelColumnIsometric.Top(parts), MainWidth, 320)) : Main(CapPlan(parts)), Main(Solid("La punta en 3D, desde abajo", SteelColumnIsometric.Top(parts), MainWidth, 320)) }
                            .Take(content.Cap == null ? 2 : 3).ToArray();
                    return parts.Gussets.Any(one => one.Group == at) ? new[] { Main(Gusset(parts, at)), Half(Plan(parts, HalfWidth, 260)), Half(BaseSolid(HalfWidth, 260)) } : new[] { Main(BaseSolid(MainWidth, 340)) };
                case SteelColumnPageTab.Top:
                    var top = Main(Solid(content.Gussets.Any(one => one.IsAtTop) ? "La punta en 3D, desde abajo" : "La punta en 3D", SteelColumnIsometric.Top(parts), MainWidth, 320));
                    return content.Cap == null ? new[] { top } : new[] { Main(CapPlan(parts)), top };
                case SteelColumnPageTab.Arrivals:
                    return parts.ArrivalAt(at) is { } arrival
                        ? new[] { Main(ArrivalSide(parts, arrival)), Half(ArrivalFace(parts, arrival)), Half(Solid("En 3D, sin la viga", SteelColumnIsometric.Arrival(parts, arrival), HalfWidth, 320)) } : new[] { Main(Tall(parts, null)) };
                case SteelColumnPageTab.Stiffeners:
                    return parts.Stiffeners.Any(one => one.Group == at)
                        ? new[] { Main(Stiffener(parts, at)), Main(Solid("Los atiesadores en 3D", SteelColumnIsometric.Stiffeners(parts, at), MainWidth, 340)) } : new[] { Main(Tall(parts, null)) };
                case SteelColumnPageTab.Holes:
                    return parts.GroupHoles.Any(hole => hole.Group == at) ? new[] { Main(Group(parts, at)), Main(Tall(parts, at)) } : new[] { Main(Tall(parts, null)) };
                default:
                    return Array.Empty<SteelBeamPicture>();
            }
        }

        private static Brush Of(int rgb)
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            return brush;
        }

        private static string Near(double value) => SteelBeamNumbers.Inches(Math.Round(value, 3));

        // ------------------------------------------------------------------ the lines on a sheet

        private static SteelBeamLook LookOf(SteelColumnShape shape) => shape.Mark != SteelColumnMark.None ? MarkLookOf(shape) : shape.Kind switch
        {
            SteelColumnShapeKind.Profile => shape.IsHidden ? SteelBeamLooks.SteelHidden : SteelBeamLooks.Steel,
            SteelColumnShapeKind.Plate => shape.IsHidden ? SteelBeamLooks.PlateHidden : SteelBeamLooks.Plate,
            SteelColumnShapeKind.Hole => shape.IsHidden ? SteelBeamLooks.HoleHidden : SteelBeamLooks.Hole,
            SteelColumnShapeKind.Stiffener => shape.IsHidden ? SteelBeamLooks.StiffenerHidden : SteelBeamLooks.Stiffener,
            SteelColumnShapeKind.Anchor => shape.IsHidden ? AnchorHidden : Anchor,
            SteelColumnShapeKind.Grout => shape.IsHidden ? GroutHidden : Grout,
            _ => shape.IsHidden ? SteelBeamLooks.GussetHidden : SteelBeamLooks.Gusset,
        };

        // What is seen first; over it what is hidden, and last the holes: a filled plate would cover them.
        private static void Draw(SteelBeamSheet sheet, SteelBeamFrame frame, IEnumerable<SteelColumnShape> shapes)
        {
            static int Order(SteelColumnShape shape) => shape.IsHidden ? 6 : shape.Kind switch
            {
                SteelColumnShapeKind.Grout => 0, SteelColumnShapeKind.Plate => 1, SteelColumnShapeKind.Profile => 2, SteelColumnShapeKind.Stiffener => 3, SteelColumnShapeKind.Hole => 7, SteelColumnShapeKind.Anchor => 5, _ => 4,
            };
            foreach (var shape in shapes.OrderBy(Order)) Draw(sheet, frame, shape, LookOf(shape));
        }

        private static void Draw(SteelBeamSheet sheet, SteelBeamFrame frame, SteelColumnShape shape, SteelBeamLook look)
        {
            if (shape.IsCircle) sheet.Circle(look, frame.X(shape.Points[0].X), frame.Y(shape.Points[0].Y), shape.Radius * frame.Scale);
            else sheet.Figure(look, shape.Points.Select(frame.At).ToArray(), shape.IsClosed);
        }

        // The ones a proposal adds or takes away.
        private static SteelBeamLook MarkLookOf(SteelColumnShape shape) =>
            shape.IsHidden ? shape.Mark == SteelColumnMark.New ? SteelBeamLooks.NewHidden : SteelBeamLooks.GoneHidden
            : shape.Kind == SteelColumnShapeKind.Hole ? HoleLookOf(shape.Mark) : shape.Mark == SteelColumnMark.New ? SteelBeamLooks.New : SteelBeamLooks.Gone;

        private static SteelBeamLook LookOf(SteelColumnSolidFace face) => face.Mark switch
        {
            SteelColumnMark.New => SteelBeamLooks.New,
            SteelColumnMark.Gone => SteelBeamLooks.Gone,
            _ => LookOf(face.Kind),
        };

        private static SteelBeamLook HoleLookOf(SteelColumnMark mark) => mark == SteelColumnMark.New ? SteelBeamLooks.NewHole : mark == SteelColumnMark.Gone ? SteelBeamLooks.GoneHole : SteelBeamLooks.Hole;

        private static SteelBeamLook LookOf(SteelColumnPieceKind kind) => kind switch
        {
            SteelColumnPieceKind.Profile => SteelBeamLooks.Steel,
            SteelColumnPieceKind.Stiffener => SteelBeamLooks.Stiffener,
            SteelColumnPieceKind.Gusset or SteelColumnPieceKind.CapGusset or SteelColumnPieceKind.SeatStiffener or SteelColumnPieceKind.Rib => SteelBeamLooks.Gusset,
            SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod => Anchor,
            SteelColumnPieceKind.Grout => Grout,
            SteelColumnPieceKind.Beam => SteelBeamLooks.Other,
            _ => SteelBeamLooks.Plate,
        };

        /// <summary>The faces of what is seen, filled, and over them its lines; then the beams, dashed, and where it is cut the mark of what goes on.</summary>
        internal static void Draw(SteelBeamSheet sheet, SteelBeamFrame frame, SteelColumnDetail detail)
        {
            foreach (var face in detail.Faces)
            {
                // All of them turn to the same side: two of one look are one path, where the ones that turn against each other would leave a hole.
                var points = face.Points.Select(frame.At).ToArray();
                if (Enumerable.Range(0, points.Length).Sum(at => points[at].X * points[(at + 1) % points.Length].Y - points[(at + 1) % points.Length].X * points[at].Y) < 0) Array.Reverse(points);
                sheet.Figure(Opaque(LookOf(face)) with { Stroke = null, Rule = FillRule.Nonzero }, points, true);
            }

            foreach (var shape in detail.Shapes.OrderBy(shape => shape.Kind == SteelColumnShapeKind.Hole ? 1 : 0))
                Draw(sheet, frame, shape, shape.Kind == SteelColumnShapeKind.Hole || (shape.Kind == SteelColumnShapeKind.Profile && shape.IsClosed) ? LookOf(shape) : LookOf(shape) with { Fill = null });
            foreach (var shape in detail.Others) Draw(sheet, frame, shape, SteelBeamLooks.SteelHidden);
            foreach (var y in new[] { (Is: detail.GoesOnDown, Y: detail.From), (Is: detail.GoesOnUp, Y: detail.To) }.Where(end => end.Is).Select(end => frame.Y(end.Y)))
            {
                var (x0, x1) = (frame.X(detail.Left) - 7, frame.X(detail.Right) + 7);
                var middle = (x0 + x1) / 2;
                sheet.Figure(SteelBeamLooks.Dimension, new[] { new Point(x0, y), new Point(middle - 7, y), new Point(middle - 3, y - 5), new Point(middle + 3, y + 5), new Point(middle + 7, y), new Point(x1, y) }, false);
            }

            if (detail.BeamGoesOn is not { } cut) return;
            var (x, y0, y1) = (frame.X(cut.X), frame.Y(cut.To) - 7, frame.Y(cut.From) + 7);
            var half = (y0 + y1) / 2;
            sheet.Figure(SteelBeamLooks.Dimension, new[] { new Point(x, y0), new Point(x, half - 7), new Point(x - 5, half - 3), new Point(x + 5, half + 3), new Point(x, half + 7), new Point(x, y1) }, false);
        }

        private static readonly Dictionary<SteelBeamLook, SteelBeamLook> Opaques = new Dictionary<SteelBeamLook, SteelBeamLook>();

        // What is behind does not show through.
        private static SteelBeamLook Opaque(SteelBeamLook look)
        {
            lock (Opaques) return Opaques.TryGetValue(look, out var opaque) ? opaque : Opaques[look] = SteelBeamLooks.Shaded(look, 1e-9);
        }

        internal static SteelBeamFrame Fit(Bounds2D bounds, double width, double height, double left, double top, double right, double bottom) =>
            SteelBeamFrame.Fit(bounds.MinX, bounds.MaxX, bounds.MinY, bounds.MaxY, width, height, left, top, right, bottom);

        internal static SteelBeamSheet Solid(string title, IReadOnlyList<SteelColumnSolidFace> faces, double width, double height)
        {
            var sheet = new SteelBeamSheet(title, width, height);
            var points = faces.SelectMany(face => face.Holes.SelectMany(hole => hole).Concat(face.Points)).ToArray(); // a hole that does not fit in its plate is seen where it goes
            if (points.Length > 0)
            {
                var frame = Fit(Bounds2D.FromPoints(points), width, height, 12, 28, 12, 10);
                foreach (var face in faces)
                {
                    sheet.Figure(face.Shade > 0 ? SteelBeamLooks.Shaded(LookOf(face), face.Shade) : Opaque(LookOf(face)), face.Points.Select(frame.At).ToArray(), true);
                    for (var at = 0; at < face.Holes.Count; at++) sheet.Figure(HoleLookOf(face.Mark == SteelColumnMark.None && at < face.HoleMarks.Count ? face.HoleMarks[at] : face.Mark), face.Holes[at].Select(frame.At).ToArray(), true);
                }
            }

            sheet.Title(title);
            return sheet;
        }

        // The holes, or the anchors, with something to say go in red, each with its number: the notices call them by it.
        private static void Mark(SteelBeamSheet sheet, SteelBeamFrame frame, IReadOnlyList<SteelColumnPlacedHole> holes, IEnumerable<SteelColumnHoleNotice> notices, double radius)
        {
            var bad = notices.SelectMany(notice => notice.Numbers).ToHashSet();
            foreach (var hole in holes.Where(hole => bad.Contains(hole.Number))) sheet.Circle(SteelBeamLooks.BadHole with { Fill = null }, frame.X(hole.X), frame.Y(-hole.Z), Math.Max(3, radius * frame.Scale));
            foreach (var hole in holes.Where(hole => bad.Contains(hole.Number) || holes.Count <= 12).Take(40))
                sheet.Text(hole.Number.ToString(CultureInfo.InvariantCulture), frame.X(hole.X), frame.Y(-hole.Z) - radius * frame.Scale - 7, bad.Contains(hole.Number) ? SteelBeamLooks.Bad : SteelBeamLooks.Soft, size: 10);
        }

        private static double[] Places(IEnumerable<double> values) => values.Select(value => Math.Round(value, 6)).Distinct().OrderBy(value => value).ToArray();

        // ------------------------------------------------------------------ the whole column

        // The frontal and the lateral side by side, at the same height; with a group of holes marked.
        private static SteelBeamSheet Tall(SteelColumnParts parts, int? marked)
        {
            const double H = 520, Top = 36, Bottom = 34;
            var sheet = new SteelBeamSheet("Vistas frontal y lateral derecha de la columna", MainWidth, H);
            var views = new[] { SteelColumnViewKind.Frontal, SteelColumnViewKind.LateralRight }.Select(kind => (Kind: kind, Detail: SteelColumnDetails.Whole(parts, kind))).ToArray();
            var (low, high) = (views.Min(view => view.Detail.Bounds.MinY), views.Max(view => view.Detail.Bounds.MaxY));
            var rooms = new[] { (Left: 62.0, Right: MainWidth / 2 - 6), (Left: MainWidth / 2 + 14, Right: MainWidth - 12) };
            var scale = Math.Min(views.Select((view, at) => (rooms[at].Right - rooms[at].Left) / Math.Max(1, view.Detail.Bounds.MaxX - view.Detail.Bounds.MinX)).Min(), (H - Top - Bottom) / Math.Max(1, high - low));
            var ground = -(parts.Column.Content.Base?.Grout ?? 0);
            for (var at = 0; at < views.Length; at++)
            {
                var (kind, detail) = views[at];
                var middle = (rooms[at].Left + rooms[at].Right) / 2;
                var frame = new SteelBeamFrame(scale, middle - (detail.Bounds.MinX + detail.Bounds.MaxX) / 2 * scale, Top + (H - Top - Bottom - (high - low) * scale) / 2 + high * scale);
                sheet.Text(SteelColumnViews.LabelOf(kind), middle, 12, SteelBeamLooks.Title, size: 12, isStrong: true);
                Draw(sheet, frame, detail);
                sheet.Line(SteelBeamLooks.Level, rooms[at].Left - 6, frame.Y(ground), rooms[at].Right + 4, frame.Y(ground));
                foreach (var arrival in parts.Arrivals)
                {
                    // Its number, at the end of the beam that is seen from its side.
                    var (x, z) = arrival.Room.At(arrival.Room.Offset + 18, 0);
                    var along = kind == SteelColumnViewKind.Frontal ? x : -z;
                    if (Math.Abs(along) > 1 && SteelColumnDetails.IsSeenFromFront(arrival.Room.Face) == (kind == SteelColumnViewKind.Frontal))
                        sheet.Text((arrival.Index + 1).ToString(CultureInfo.InvariantCulture), frame.X(along) + Math.Sign(along) * 8, frame.Y((arrival.Top + arrival.Bottom) / 2), SteelBeamLooks.Soft, size: 10.5);
                }

                if (marked is int group)
                    foreach (var hole in parts.GroupHoles.Where(hole => hole.Group == group).Select(hole => hole.Hole))
                    {
                        var (x, z) = hole.Room.At(hole.Room.Offset, hole.Across);
                        sheet.Circle(SteelBeamLooks.Marked, frame.X(kind == SteelColumnViewKind.Frontal ? x : -z), frame.Y(hole.Y), Math.Max(2.4, hole.Width / 2 * scale));
                    }

                if (kind != SteelColumnViewKind.Frontal) continue;
                sheet.Down(frame.Y(parts.Column.Height), frame.Y(0), 48, SteelBeamNumbers.Inches(parts.Column.Height), isLeft: true);
                sheet.Text(Math.Round(parts.Column.Height / 12, 2).ToString("0.##", CultureInfo.InvariantCulture) + " ft", 42, (frame.Y(parts.Column.Height) + frame.Y(0)) / 2 + 14, SteelBeamLooks.Measure, 1);
            }

            sheet.Text(parts.Arrivals.Count > 0 ? "las vigas van punteadas: son de otra pieza" : "la línea de abajo es el piso", MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            return sheet;
        }

        private static SteelBeamSheet Plan(SteelColumnParts parts, double width, double height)
        {
            var sheet = new SteelBeamSheet("Vista planta de la columna", width, height);
            var detail = SteelColumnDetails.Whole(parts, SteelColumnViewKind.Planta);
            Draw(sheet, Fit(detail.Bounds, width, height, 14, 28, 14, 26), detail);
            sheet.Text("el frente va hacia abajo", width / 2, height - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title(SteelColumnViews.LabelOf(SteelColumnViewKind.Planta));
            return sheet;
        }

        // ------------------------------------------------------------------ «Placa base»

        internal static SteelBeamSheet BasePlan(SteelColumnParts parts)
        {
            const double H = 450;
            var plate = parts.Column.Content.Base;
            var sheet = new SteelBeamSheet("La placa base, desde arriba", MainWidth, H);
            var detail = SteelColumnDetails.Whole(parts, SteelColumnViewKind.Planta);
            var frame = Fit(detail.Bounds, MainWidth, H, 96, 70, 96, 58);
            Draw(sheet, frame, detail);
            Mark(sheet, frame, parts.Anchors, SteelColumnRules.BaseNoticesOf(parts), (parts.AnchorSize?.Washer ?? 1) / 2 * 1.1);

            var (left, right, back, front) = (plate.MoveX - plate.Width / 2, plate.MoveX + plate.Width / 2, plate.MoveZ - plate.Depth / 2, plate.MoveZ + plate.Depth / 2);
            var (x0, x1, y0, y1) = (frame.X(detail.Bounds.MinX), frame.X(detail.Bounds.MaxX), frame.Y(detail.Bounds.MaxY), frame.Y(detail.Bounds.MinY));
            sheet.Across(frame.X(left), frame.X(right), y1 + 12, "ancho " + SteelBeamNumbers.Inches(plate.Width));
            sheet.Down(frame.Y(-back), frame.Y(-front), x1 + 12, "fondo " + SteelBeamNumbers.Inches(plate.Depth));
            var (xs, zs) = (Places(parts.Anchors.Select(anchor => anchor.X)), Places(parts.Anchors.Select(anchor => anchor.Z)));
            if (xs.Length > 1) sheet.Across(frame.X(xs[0]), frame.X(xs[1]), y0 - 12, Near(xs[1] - xs[0]), isOver: true);
            if (zs.Length > 1) sheet.Down(frame.Y(-zs[0]), frame.Y(-zs[1]), x0 - 12, Near(zs[1] - zs[0]), isLeft: true);
            if (xs.Length > 0) sheet.Across(frame.X(left), frame.X(xs[0]), y0 - 34, "orilla " + Near(xs[0] - left), isOver: true);
            if (zs.Length > 0) sheet.Down(frame.Y(-zs[^1]), frame.Y(-front), x0 - 12, "orilla " + Near(front - zs[^1]), isLeft: true);
            sheet.Text("el frente de la columna va hacia abajo", MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            var isOne = parts.Anchors.Count == 1;
            sheet.Title("Placa base, desde arriba · " + parts.Anchors.Count + (plate.AnchorsDrawn
                ? (isOne ? " ancla de " : " anclas de ") + SteelBeamNumbers.Inches(plate.AnchorDiameter) + ", barreno Ø " + SteelBeamNumbers.Inches(parts.AnchorHole)
                : (isOne ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(parts.AnchorHole) + " para ancla de " + SteelBeamNumbers.Inches(plate.AnchorDiameter)));
            return sheet;
        }

        internal static SteelBeamSheet BaseSide(SteelColumnParts parts)
        {
            const double H = 240;
            var plate = parts.Column.Content.Base;
            var sheet = new SteelBeamSheet("La base, de frente", HalfWidth, H);
            var detail = SteelColumnDetails.Base(parts, isFromFront: true);
            var frame = Fit(detail.Bounds, HalfWidth, H, 12, 34, 92, 34);
            Draw(sheet, frame, detail);
            var x = frame.X(detail.Bounds.MaxX) + 10;
            sheet.Down(frame.Y(plate.Thickness), frame.Y(0), x, string.Empty);
            sheet.Text("placa " + SteelBeamSizes.ThicknessText(plate.Thickness), x + 6, frame.Y(plate.Thickness) - 4, SteelBeamLooks.Measure, 0);
            if (plate.Grout > 0)
            {
                sheet.Down(frame.Y(0), frame.Y(-plate.Grout), x, string.Empty);
                sheet.Text("grout " + SteelBeamNumbers.Inches(plate.Grout), x + 6, frame.Y(-plate.Grout) + 2, SteelBeamLooks.Measure, 0);
            }

            sheet.Line(SteelBeamLooks.Level, 6, frame.Y(-plate.Grout), x - 4, frame.Y(-plate.Grout));
            sheet.Text("concreto", 8, frame.Y(-plate.Grout) + 10, SteelBeamLooks.Soft, 0, 10.5);
            sheet.Title("La base, de frente");
            return sheet;
        }

        internal static SteelBeamSheet BaseSolid(SteelColumnParts parts, double width, double height) => Solid("La base en 3D", SteelColumnIsometric.Base(parts), width, height);

        // ------------------------------------------------------------------ «Cartabones»

        private static SteelBeamSheet Gusset(SteelColumnParts parts, int group)
        {
            const double H = 350;
            var gusset = parts.Column.Content.Gussets[group];
            var placed = parts.Gussets.Where(one => one.Group == group).ToArray();
            // From where the first ones are seen from their side; of the two sides, the one at the right of the paper.
            var isFront = SteelColumnDetails.IsSeenFromFront(placed[0].Room.Face);
            double Outwards(SteelColumnPlacedGusset one) => one.Room.At(1, 0) is var out_ ? (isFront ? out_.X : -out_.Z) : 0;
            var shown = placed.Where(one => SteelColumnDetails.IsSeenFromFront(one.Room.Face) == isFront).OrderByDescending(Outwards).First();
            var side = Outwards(shown) > 0 ? 1 : -1;
            var sheet = new SteelBeamSheet("El cartabón, de lado", MainWidth, H);
            var detail = gusset.IsAtTop ? SteelColumnDetails.Top(parts, isFront) : SteelColumnDetails.Base(parts, isFront);
            var frame = Fit(detail.Bounds, MainWidth, H, 100, 56, 100, 40);
            Draw(sheet, frame, detail);
            double X(double out_) => frame.X(side * out_);
            var (start, foot, tip) = gusset.IsAtTop ? (shown.Room.Offset, parts.ProfileEnd, parts.ProfileEnd - gusset.Tall) : (shown.Room.Offset, parts.ProfileStart, parts.ProfileStart + gusset.Tall);
            var beyond = frame.Y(tip) + (gusset.IsAtTop ? 12 : -12);
            sheet.Across(X(start), X(start + gusset.Along), beyond, string.Empty);
            sheet.Text("a lo largo " + SteelBeamNumbers.Inches(gusset.Along), X(start + gusset.Along) + side * 8, beyond, SteelBeamLooks.Measure, side > 0 ? 0 : 1);
            sheet.Down(Math.Min(frame.Y(tip), frame.Y(foot)), Math.Max(frame.Y(tip), frame.Y(foot)), X(start + gusset.Along) + side * 20, "alto " + SteelBeamNumbers.Inches(gusset.Tall), isLeft: side < 0);
            if (gusset.Clip > 0) sheet.Text("chaflán " + SteelBeamNumbers.Inches(gusset.Clip), MainWidth / 2, H - 12, SteelBeamLooks.Measure);
            sheet.Title("El cartabón, de lado · " + SteelBeamSizes.ThicknessText(gusset.Thickness));
            return sheet;
        }

        // ------------------------------------------------------------------ «Punta»

        private static SteelBeamSheet CapPlan(SteelColumnParts parts)
        {
            const double H = 410;
            var cap = parts.Column.Content.Cap;
            var sheet = new SteelBeamSheet("La tapa, desde arriba", MainWidth, H);
            var detail = SteelColumnDetails.Cap(parts);
            var frame = Fit(detail.Bounds, MainWidth, H, 96, 60, 96, 60);
            Draw(sheet, frame, detail.Shapes);
            foreach (var shape in detail.Others) Draw(sheet, frame, shape, SteelBeamLooks.Level);
            if (cap.Holes != null) Mark(sheet, frame, parts.CapHoles, SteelColumnRules.CapNoticesOf(parts), cap.Holes.Diameter / 2 * 1.25);

            var (left, right, back, front) = (cap.MoveX - cap.Width / 2, cap.MoveX + cap.Width / 2, cap.MoveZ - cap.Depth / 2, cap.MoveZ + cap.Depth / 2);
            var (x0, x1, y0, y1) = (frame.X(detail.Bounds.MinX), frame.X(detail.Bounds.MaxX), frame.Y(detail.Bounds.MaxY), frame.Y(detail.Bounds.MinY));
            sheet.Across(frame.X(left), frame.X(right), y1 + 12, "ancho " + SteelBeamNumbers.Inches(cap.Width));
            sheet.Down(frame.Y(-back), frame.Y(-front), x1 + 12, "fondo " + SteelBeamNumbers.Inches(cap.Depth));
            var (xs, zs) = (Places(parts.CapHoles.Select(hole => hole.X)), Places(parts.CapHoles.Select(hole => hole.Z)));
            if (xs.Length > 1) sheet.Across(frame.X(xs[0]), frame.X(xs[1]), y0 - 12, Near(xs[1] - xs[0]), isOver: true);
            if (zs.Length > 1) sheet.Down(frame.Y(-zs[0]), frame.Y(-zs[1]), x0 - 12, Near(zs[1] - zs[0]), isLeft: true);
            sheet.Text(detail.Others.Count > 0 ? "el perfil y la viga de encima van punteados" : "el perfil va punteado; el frente, hacia abajo", MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title("La tapa, desde arriba · " + (cap.Holes == null ? "sin barrenos" : parts.CapHoles.Count + (parts.CapHoles.Count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(cap.Holes.Diameter)));
            return sheet;
        }

        // ------------------------------------------------------------------ «Vigas que recibe»

        private static SteelBeamSheet ArrivalSide(SteelColumnParts parts, SteelColumnPlacedArrival placed)
        {
            const double H = 400;
            var (arrival, room) = (placed.Arrival, placed.Room);
            var isFront = SteelColumnDetails.IsSeenFromFront(room.Face);
            var side = room.At(1, 0) is var out_ && (isFront ? out_.X : -out_.Z) > 0 ? 1 : -1;
            var sheet = new SteelBeamSheet("La viga que llega, de lado", MainWidth, H);
            var detail = SteelColumnDetails.Arrival(parts, placed, isFromBeam: false);
            var frame = Fit(detail.Bounds, MainWidth, H, side > 0 ? 104 : 118, 44, side > 0 ? 118 : 104, detail.IsOpened ? 46 : 30);
            Draw(sheet, frame, detail);
            double X(double outwards) => frame.X(side * outwards);
            var (start, y0, y1) = (room.Offset, frame.Y(placed.Top), frame.Y(placed.Bottom));
            var behind = side > 0 ? frame.X(detail.Bounds.MinX) - 10 : frame.X(detail.Bounds.MaxX) + 10; // the other side of the column
            var beyond = X(Math.Max(Math.Abs(detail.Bounds.MinX), Math.Abs(detail.Bounds.MaxX)));
            // The text of a measure from the column goes out of the beam.
            void FromColumn(double to, double y, string text)
            {
                sheet.Across(X(start), X(start + to), y, string.Empty);
                sheet.Text(text, X(start + to) + side * 8, y, SteelBeamLooks.Measure, side > 0 ? 0 : 1);
            }

            sheet.Line(SteelBeamLooks.Level, X(start), y0, beyond + side * 12, y0);
            sheet.Text("arriba: " + Near(placed.Top), beyond + side * 14, y0, SteelBeamLooks.Measure, side > 0 ? 0 : 1);
            switch (arrival.Kind)
            {
                case SteelColumnArrivalKind.Seat when placed.Legs is { } legs:
                    sheet.Down(y1, frame.Y(placed.Bottom - legs.Up), behind, SteelBeamNumbers.Inches(legs.Up), isLeft: side > 0);
                    sheet.Text("asiento a " + Near(placed.Bottom), behind, y1 - 10, SteelBeamLooks.Measure, side > 0 ? 1 : 0);
                    FromColumn(arrival.Seat.FromColumn, frame.Y(placed.Bottom - legs.Up) + 10, "barreno a " + SteelBeamNumbers.Inches(arrival.Seat.FromColumn));
                    break;
                case SteelColumnArrivalKind.ShearTab:
                    var (tab, high) = (arrival.Tab, placed.TabTop);
                    sheet.Down(frame.Y(high), frame.Y(high - tab.Height), behind, "alto " + SteelBeamNumbers.Inches(tab.Height), isLeft: side > 0);
                    FromColumn(tab.FromColumn, frame.Y(placed.Top) - 12, "barrenos a " + SteelBeamNumbers.Inches(tab.FromColumn));
                    FromColumn(tab.Width, y1 + 12, "ancho " + SteelBeamNumbers.Inches(tab.Width));
                    if (tab.Rows > 1) sheet.Down(frame.Y(high - tab.FirstRow), frame.Y(high - tab.FirstRow - tab.Pitch), beyond + side * 12, "paso " + SteelBeamNumbers.Inches(tab.Pitch), isLeft: side < 0);
                    break;
                case SteelColumnArrivalKind.FlangePlates:
                    var plates = arrival.FlangePlates;
                    sheet.Down(frame.Y(placed.To), frame.Y(placed.From), behind, "alto " + Near(placed.To - placed.From), isLeft: side > 0);
                    FromColumn(plates.FromColumn, frame.Y(placed.To) - 12, "primera fila a " + SteelBeamNumbers.Inches(plates.FromColumn));
                    FromColumn(plates.Reach, frame.Y(placed.From) + 12, "salen " + SteelBeamNumbers.Inches(plates.Reach));
                    break;
                case SteelColumnArrivalKind.Bracket:
                    var bracket = arrival.Bracket;
                    sheet.Down(y1, frame.Y(placed.From), behind, "alto " + SteelBeamNumbers.Inches(bracket.Thickness + bracket.RibHeight), isLeft: side > 0);
                    FromColumn(bracket.Reach, frame.Y(placed.From) + 10, "sale " + SteelBeamNumbers.Inches(bracket.Reach));
                    break;
                default:
                    sheet.Down(frame.Y(placed.To), frame.Y(placed.From), behind, (arrival.Kind == SteelColumnArrivalKind.BeamPlate ? "placa " : "ángulos ") + Near(placed.To - placed.From), isLeft: side > 0);
                    break;
            }

            if (detail.IsOpened) sheet.Text(parts.Section.IsAngle ? "sin el ala que la tapa, para verla" : "sin el patín que la tapa, para verla", MainWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title(char.ToUpperInvariant(room.Name[0]) + room.Name.Substring(1) + " · visto " + (isFront ? "de frente" : "de lado"));
            return sheet;
        }

        private static SteelBeamSheet ArrivalFace(SteelColumnParts parts, SteelColumnPlacedArrival placed)
        {
            const double H = 320;
            var sheet = new SteelBeamSheet("Desde donde llega la viga", HalfWidth, H);
            var detail = SteelColumnDetails.Arrival(parts, placed, isFromBeam: true);
            var frame = Fit(detail.Bounds, HalfWidth, H, 20, 58, 74, 30);
            Draw(sheet, frame, detail);
            var (top, x) = (frame.Y(detail.Bounds.MaxY), frame.X(detail.Bounds.MaxX) + 10);
            if (placed.Holes.Count > 0)
            {
                var (ts, ys) = (Places(placed.Holes.Select(hole => hole.Across)), Places(placed.Holes.Select(hole => hole.Y)).Reverse().ToArray());
                if (ts.Length > 1) sheet.Across(frame.X(ts[0]), frame.X(ts[1]), top - 12, "gramil " + Near(ts[1] - ts[0]), isOver: true);
                sheet.Down(frame.Y(placed.Top), frame.Y(ys[0]), x, Near(placed.Top - ys[0]));
                if (ys.Length > 1) sheet.Down(frame.Y(ys[0]), frame.Y(ys[1]), x, "paso " + Near(ys[0] - ys[1]));
            }
            else if (placed.Arrival.Kind is SteelColumnArrivalKind.Seat or SteelColumnArrivalKind.Bracket or SteelColumnArrivalKind.FlangePlates)
            {
                var wide = placed.Arrival.Seat?.Length ?? placed.Arrival.Bracket?.Width ?? placed.Arrival.FlangePlates?.Width ?? 0;
                sheet.Across(frame.X(placed.Room.Middle - wide / 2), frame.X(placed.Room.Middle + wide / 2), top - 12, (placed.Arrival.Seat != null ? "largo " : "ancho ") + SteelBeamNumbers.Inches(wide), isOver: true);
            }

            sheet.Text("la viga va punteada", HalfWidth / 2, H - 10, SteelBeamLooks.Soft, size: 10.5);
            sheet.Title("Desde donde llega la viga");
            return sheet;
        }

        // ------------------------------------------------------------------ «Atiesadores»

        private static SteelBeamSheet Stiffener(SteelColumnParts parts, int group)
        {
            const double H = 350;
            var sheet = new SteelBeamSheet("El atiesador, en un corte de la columna", MainWidth, H);
            var detail = SteelColumnDetails.Stiffeners(parts, group);
            var frame = Fit(detail.Bounds, MainWidth, H, 100, 44, 100, 54);
            Draw(sheet, frame, detail.Shapes);
            var one = Bounds2D.FromPoints(detail.Shapes.First(shape => shape.Kind == SteelColumnShapeKind.Stiffener).Points);
            var isAcross = SteelColumnDetails.IsSeenFromFront(parts.Section.RoomsOf(SteelColumnPlace.First)[0].Face); // the depth of the section goes from side to side
            var (long_, wide) = ("largo " + Near(parts.StiffenerLength), "ancho " + SteelBeamNumbers.Inches(parts.StiffenerWidth));
            sheet.Across(frame.X(one.MinX), frame.X(one.MaxX), frame.Y(detail.Bounds.MinY) + 14, isAcross ? long_ : wide);
            sheet.Down(frame.Y(one.MaxY), frame.Y(one.MinY), frame.X(detail.Bounds.MaxX) + 16, isAcross ? wide : long_);
            var stiffener = parts.Column.Content.Stiffeners[group];
            if (stiffener.Clip > 0) sheet.Text("chaflán de " + SteelBeamNumbers.Inches(stiffener.Clip) + " junto al alma, para librar la curva del perfil", MainWidth / 2, H - 12, SteelBeamLooks.Measure);
            sheet.Title("El atiesador, en un corte de la columna · " + SteelBeamSizes.ThicknessText(stiffener.Thickness));
            return sheet;
        }

        // ------------------------------------------------------------------ «Troqueles»

        private static SteelBeamSheet Group(SteelColumnParts parts, int at)
        {
            const double H = 370;
            var group = parts.Column.Content.HoleGroups[at];
            var holes = parts.GroupHoles.Where(hole => hole.Group == at).Take(group.Rows * group.Across).Select(hole => hole.Hole).ToArray();
            var (room, sheet) = (holes[0].Room, new SteelBeamSheet("El grupo de troqueles, de cerca", MainWidth, H));
            var detail = SteelColumnDetails.Holes(parts, at);
            // The holes are in the picture also when they are out of the section.
            var frame = SteelBeamFrame.Fit(Math.Min(detail.Bounds.MinX, holes.Min(hole => hole.Across - hole.Width / 2)), Math.Max(detail.Bounds.MaxX, holes.Max(hole => hole.Across + hole.Width / 2)),
                Math.Min(detail.Bounds.MinY, holes.Min(hole => hole.Y - hole.Height / 2)), Math.Max(detail.Bounds.MaxY, holes.Max(hole => hole.Y + hole.Height / 2)), MainWidth, H, 100, 54, 110, 52);
            Draw(sheet, frame, detail);
            foreach (var hole in holes) sheet.Figure(SteelBeamLooks.Marked, Round(frame.X(hole.Across), frame.Y(hole.Y), Math.Max(2.6, hole.Width / 2 * frame.Scale), Math.Max(2.6, hole.Height / 2 * frame.Scale)), true);

            var (ts, ys) = (Places(holes.Select(hole => hole.Across)), Places(holes.Select(hole => hole.Y)));
            var edge = room.Middle - room.Width / 2;
            if (ts.Length > 1) sheet.Across(frame.X(ts[0]), frame.X(ts[1]), frame.Y(detail.Bounds.MaxY) - 12, "cada " + SteelBeamNumbers.Inches(group.Gage), isOver: true);
            if (ys.Length > 1) sheet.Down(frame.Y(ys[1]), frame.Y(ys[0]), frame.X(detail.Bounds.MaxX) + 14, "cada " + SteelBeamNumbers.Inches(group.Pitch));
            if (ts[0] - edge > 1e-6) sheet.Across(frame.X(edge), frame.X(ts[0]), frame.Y(detail.Bounds.MinY) + 12, (room.IsWeb ? "al patín " : "orilla ") + Near(ts[0] - edge));
            sheet.Text("el primero, a " + SteelBeamNumbers.Inches(group.At) + (group.From == SteelColumnFrom.Bottom ? " desde abajo" : " desde la punta"), MainWidth / 2, H - 12, SteelBeamLooks.Measure);
            var place = parts.Section.HolePlaces().FirstOrDefault(one => one.Place == group.Place).Name ?? "Troqueles";
            sheet.Title(place + " · " + (group.SlotLength is double slot ? "óvalo de " + SteelBeamNumbers.Inches(group.Diameter) + " × " + SteelBeamNumbers.Inches(slot) : "Ø " + SteelBeamNumbers.Inches(group.Diameter)));
            return sheet;
        }

        // A round hole, or a slotted one standing.
        private static Point[] Round(double x, double y, double radius, double half)
        {
            var straight = Math.Max(0, half - radius);
            return Enumerable.Range(0, 24).Select(at => at * Math.PI / 12).Select(angle => new Point(x + radius * Math.Cos(angle), y + radius * Math.Sin(angle) + (Math.Sin(angle) >= 0 ? straight : -straight))).ToArray();
        }
    }
}
