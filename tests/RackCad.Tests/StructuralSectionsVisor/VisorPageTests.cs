using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RackCad.StructuralSections.Visor;
using Xunit;
using static RackCad.Tests.VisorTestSupport;

namespace RackCad.Tests
{
    /// <summary>I-93 G3 — the page. Each test reads the HTML back and compares it with the engine, with the table or with the design.</summary>
    public class VisorPageTests
    {
        private static readonly int[] Rotations = { 0, 90, 180, 270 };

        private static readonly (DrawingView View, string Key, string Name, string Side)[] Views =
        {
            (DrawingView.Section, "seccion", "Sección", "Se mira desde +Z: X hacia la derecha, Y hacia arriba."),
            (DrawingView.LongitudinalX, "longitudinal-x", "Longitudinal X", "Se mira desde −X: Z hacia la derecha, Y hacia arriba."),
            (DrawingView.LongitudinalY, "longitudinal-y", "Longitudinal Y", "Se mira desde +Y: Z hacia la derecha, X hacia arriba."),
            (DrawingView.Isometric, "isometrica", "Isométrica", "Se mira desde (1, 1, 1): Z hacia arriba.")
        };

        public static TheoryData<int> CaseNumbers => new TheoryData<int> { 1, 2, 3, 4, 5, 6 };

        // ================================================================ INV-05

        /// <summary>Every view of every posture, against what the engine draws for that posture and that view.</summary>
        [Theory]
        [MemberData(nameof(CaseNumbers))]
        public void INV05_LA_PAGINA_ENSENA_EL_DIBUJO_DEL_MOTOR(int number)
        {
            var spec = Pieces.Cases[number - 1];
            var seen = 0;

            foreach (var rotation in Rotations)
            {
                foreach (var mirrored in new[] { false, true })
                {
                    var piece = RackCadAdapter.Draw(spec with { RotationDegrees = rotation, Mirrored = mirrored });

                    foreach (var view in Views)
                    {
                        SameDrawing(piece.Drawing(view.View), piece.Corners.Select(corner => corner.In(view.View)), Id(number, rotation, mirrored, view.Key));
                        seen++;
                    }
                }
            }

            foreach (var step in RackCadAdapter.Turn(spec))
            {
                SameDrawing(step.Strokes, step.Corners, Id(number, (int)spec.RotationDegrees, spec.Mirrored, "vuelta-" + step.Step));
                seen++;
            }

            Assert.Equal(56, seen);
            Assert.Equal(seen, PageOnTest.Real.Drawings.Count(drawing => drawing.Id.StartsWith("caso-" + number + "_", StringComparison.Ordinal)));
        }

        [Fact]
        public void INV05_TAMBIEN_EL_CONTROL_Y_NO_HAY_NINGUN_DIBUJO_MAS()
        {
            var control = RackCadAdapter.Draw(Pieces.Control);

            foreach (var view in Views)
            {
                SameDrawing(control.Drawing(view.View), control.Corners.Select(corner => corner.In(view.View)), "control-1_0_no_" + view.Key);
            }

            Assert.Equal(336 + 4, PageOnTest.Real.Drawings.Count);
            Assert.Equal(336 + 4, PageOnTest.Real.Drawings.Select(drawing => drawing.Id).Distinct().Count());
        }

        /// <summary>What the controls can ask for is in the page: a missing drawing would leave the screen empty.</summary>
        [Fact]
        public void INV05_LOS_CONTROLES_LLEVAN_A_DIBUJOS_QUE_EXISTEN()
        {
            string[] Options(string id) => PageOnTest.Real.Element(id).Descendants("option").Select(option => (string)option.Attribute("value")).ToArray();

            var cameras = Views.Select(view => view.Key).Concat(Enumerable.Range(0, 24).Select(step => "vuelta-" + step)).ToArray();

            Assert.Equal(new[] { "caso-1", "caso-2", "caso-3", "caso-4", "caso-5", "caso-6", "control-1" }, Options("pieza"));
            Assert.Equal(new[] { "0", "90", "180", "270" }, Options("giro"));
            Assert.Equal(new[] { "no", "si" }, Options("espejo"));
            Assert.Equal(cameras, Options("camara"));
            Assert.Equal(new[] { "contorno", "hueco", "perfil", "perfil-hueco", "larga", "larga-hueco" },
                PageOnTest.Real.Element("lineas").Descendants("input").Select(input => (string)input.Attribute("value")));

            // The own posture of each piece, which is where the page starts and the only one with a turn.
            Assert.Equal(new[] { "0_no", "0_no", "0_no", "0_no", "90_si", "90_si", "0_no" },
                PageOnTest.Real.Element("pieza").Elements("option").Select(option => (string)option.Attribute("data-propia")));

            var links = PageOnTest.Real.Root.Descendants().Attributes("data-ir").Select(link => link.Value).ToArray();
            Assert.Equal(24, links.Distinct().Count());
            Assert.All(links, link => PageOnTest.Real.Drawing(link));
        }

        private static void SameDrawing(IReadOnlyList<DrawnStroke> engine, IEnumerable<(DrawingPoint Start, DrawingPoint End)> corners, string id)
        {
            var page = PageOnTest.Real.Drawing(id);

            Assert.True(engine.Count == page.Strokes.Count, id + ": el motor entrega " + engine.Count + " curvas y la página tiene " + page.Strokes.Count);

            for (var i = 0; i < engine.Count; i++)
            {
                var where = id + ", curva " + (i + 1);
                Assert.True(engine[i].Role == page.Strokes[i].Role, where + ": cambia el papel");
                Assert.True(engine[i].IsClosed == page.Strokes[i].IsClosed, where + ": cambia el cierre");
                SamePoints(engine[i].Points, page.Strokes[i].Points, where);
            }

            // And it can be seen: nothing falls outside the frame the page starts with.
            Assert.All(page.Strokes.SelectMany(stroke => stroke.Points), point => Assert.True(
                point.H > page.Frame[0] && point.H < page.Frame[0] + page.Frame[2] && point.V > page.Frame[1] && point.V < page.Frame[1] + page.Frame[3],
                id + ": hay un punto fuera del marco"));

            var ends = corners.ToArray();
            SamePoints(ends.Select(end => end.Start).Concat(ends.Select(end => end.End)).ToArray(), page.Corners, id + ", esquinas");
        }

        /// <summary>The same numbers to the last digit, with the vertical upside down.</summary>
        private static void SamePoints(IReadOnlyList<DrawingPoint> engine, IReadOnlyList<DrawingPoint> page, string where)
        {
            Assert.True(engine.Count == page.Count, where + ": " + engine.Count + " puntos del motor y " + page.Count + " en la página");

            for (var i = 0; i < engine.Count; i++)
            {
                Assert.True(engine[i].H == page[i].H && engine[i].V == -page[i].V, where + ", punto " + (i + 1) + ": no es el del motor con la vertical invertida");
            }
        }

        // ================================================================ the table on top, the names and the distances

        [Fact]
        public void LA_TABLA_SE_SUPERPONE_TAL_CUAL_Y_SOLO_DONDE_LA_HAY()
        {
            var withTable = Enumerable.Range(1, 6).SelectMany(number => Views.Select(view => (Id: OwnId(number, view.Key), Table: Table(number).In(view.View))))
                .Concat(Views.Select(view => (Id: "control-1_0_no_" + view.Key, Table: Table(4).In(view.View))))
                .ToArray();

            Assert.Equal(withTable.Select(one => one.Id).OrderBy(id => id, StringComparer.Ordinal),
                PageOnTest.Real.Drawings.Where(drawing => drawing.Table != null).Select(drawing => drawing.Id).OrderBy(id => id, StringComparer.Ordinal));

            foreach (var (id, table) in withTable)
            {
                var page = PageOnTest.Real.Drawing(id).Table;
                Assert.Equal(table.Select(stroke => (stroke.Role, stroke.IsClosed)), page.Select(stroke => (stroke.Role, stroke.IsClosed)));

                for (var i = 0; i < table.Count; i++)
                {
                    var drawn = new DrawnStroke(page[i].Role, page[i].IsClosed, page[i].Points.Select(point => new DrawingPoint(point.H, -point.V)));

                    // 0.00001 is what the design allows, and as much again is what the measurement may be wrong by.
                    Assert.InRange(StrokeDistance.Between(new[] { table[i] }, new[] { drawn }).Value, 0.0, 0.00002);
                    Assert.All(table[i].Sides, side => Assert.Contains(drawn.Points, point => Gap(point, side.From) == 0.0));
                }
            }
        }

        /// <summary>P-07 and P-06: the names and the coordinates against the TABLE, and every distance worked out again from them.</summary>
        [Theory]
        [MemberData(nameof(CaseNumbers))]
        public void LA_PAGINA_MIDE_LAS_ESQUINAS_QUE_NOMBRA_Y_EN_3D(int number)
        {
            var spec = Pieces.Cases[number - 1];
            var table = Table(number);
            var piece = PageOnTest.Real.Measures.GetProperty("caso-" + number);
            var names = Strings(piece.GetProperty("nombres"));
            var world = table.Corners.Select(corner => corner.Start).Concat(table.Corners.Select(corner => corner.End)).ToArray();
            var length = spec.Length.ToString(CultureInfo.InvariantCulture);

            Assert.Equal(
                table.Corners.Select(corner => corner.Name + " en z = 0").Concat(table.Corners.Select(corner => corner.Name + " en z = " + length)),
                names.Select(name => name.Replace(" (redondeo)", string.Empty)));

            // Where there is a rounding there is no corner, and the page says so: 4 fillets of a W, 2 of a channel, 8 of a tube.
            Assert.Equal(new[] { 16, 8, 0, 32, 0, 0 }[number - 1], names.Count(name => name.EndsWith(" (redondeo)", StringComparison.Ordinal)));

            var postures = piece.GetProperty("posiciones").EnumerateObject().ToArray();
            Assert.Equal(8, postures.Length);

            foreach (var posture in postures)
            {
                var isOwn = posture.Name == OwnPosture(number);
                var moved = RackCadAdapter.Draw(spec with { RotationDegrees = PageOnTest.Number(posture.Name.Split('_')[0]), Mirrored = posture.Name.EndsWith("si", StringComparison.Ordinal) });
                var expected = isOwn ? world : moved.Corners.Select(corner => corner.Start).Concat(moved.Corners.Select(corner => corner.End)).ToArray();
                var shown = Strings(posture.Value.GetProperty("coordenadas"));

                for (var i = 0; i < expected.Length; i++)
                {
                    var numbers = Regex.Match(shown[i], @"^X (-?\d+\.\d{4}), Y (-?\d+\.\d{4}), Z (-?\d+\.\d{4})$");
                    Assert.True(numbers.Success, shown[i]);
                    Near(expected[i].X, numbers.Groups[1].Value);
                    Near(expected[i].Y, numbers.Groups[2].Value);
                    Near(expected[i].Z, numbers.Groups[3].Value);
                }

                // Turning, mirroring or placing a piece does not change how far apart its corners are.
                EveryPair(posture.Value.GetProperty("real"), expected.Length, (i, j) => Math.Sqrt(
                    Square(world[i].X - world[j].X) + Square(world[i].Y - world[j].Y) + Square(world[i].Z - world[j].Z)));

                // On the drawing, only in the four views of the own posture.
                Assert.Equal(isOwn, posture.Value.TryGetProperty("dibujo", out var onDrawing));

                if (isOwn)
                {
                    Assert.Equal(Views.Select(view => view.Key), onDrawing.EnumerateObject().Select(view => view.Name));

                    foreach (var view in Views)
                    {
                        var corners = PageOnTest.Real.Drawing(OwnId(number, view.Key)).Corners;
                        EveryPair(onDrawing.GetProperty(view.Key), corners.Count, (i, j) => Gap(corners[i], corners[j]));
                    }
                }
            }
        }

        /// <summary>The two figures the design asks the Owner to look at (§9, OV-03 and OV-04).</summary>
        [Theory]
        [InlineData(3, "11.4310")]
        [InlineData(5, "12.7541")]
        [InlineData(6, "12.7541")]
        public void DE_E2_A_E6_HAY_14_REALES_Y_OTRA_COSA_EN_EL_DIBUJO(int number, string onDrawing)
        {
            var piece = PageOnTest.Real.Measures.GetProperty("caso-" + number);
            var names = Strings(piece.GetProperty("nombres")).ToList();
            var posture = piece.GetProperty("posiciones").GetProperty(OwnPosture(number));
            var (from, to) = (names.IndexOf("E2 en z = 0"), names.IndexOf("E6 en z = 12"));

            Assert.Equal("14.0000", posture.GetProperty("real")[to][from].GetString());
            Assert.Equal(onDrawing, posture.GetProperty("dibujo").GetProperty("isometrica")[to][from].GetString());
        }

        private static void EveryPair(JsonElement rows, int count, Func<int, int, double> expected)
        {
            Assert.Equal(count, rows.GetArrayLength());

            for (var i = 0; i < count; i++)
            {
                Assert.Equal(i, rows[i].GetArrayLength());

                for (var j = 0; j < i; j++)
                {
                    Near(expected(i, j), rows[i][j].GetString());
                }
            }
        }

        private static void Near(double expected, string shown)
        {
            Assert.Matches(@"^-?\d+\.\d{4}$", shown);
            Assert.NotEqual("-0.0000", shown);
            Assert.InRange(Math.Abs(expected - PageOnTest.Number(shown)), 0.0, 0.00005 + 1e-9);
        }

        // ================================================================ INV-07

        [Fact]
        public void INV07_LA_PAGINA_NO_CALCULA_GEOMETRIA()
        {
            Assert.Empty(GeometryIn(PageOnTest.Real.Html));

            // The guard is known to be able to fail.
            Assert.NotEmpty(GeometryIn("var d = Math.sqrt(x);"));
            Assert.NotEmpty(GeometryIn("var m = Math; m.max(1, 2);"));
            Assert.NotEmpty(GeometryIn("with (algo) { d = hypot(a, b); }"));
            Assert.NotEmpty(GeometryIn("x = r * cos (a);"));
            Assert.NotEmpty(GeometryIn("d = (a - b) ** 0.5;"));
            Assert.NotEmpty(GeometryIn("d = dx * dx + dy * dy;"));
            Assert.NotEmpty(GeometryIn("var m = svg.getScreenCTM();"));
            Assert.NotEmpty(GeometryIn("new DOMMatrix();"));
            Assert.NotEmpty(GeometryIn("<g transform=\"scale(1,-1)\">"));
            Assert.NotEmpty(GeometryIn("g { rotate: 45deg; }"));
            Assert.NotEmpty(GeometryIn("var l = curva.getTotalLength();"));
            Assert.Empty(GeometryIn("encuadre.ancho = encuadre.ancho * factor;"));
        }

        private static IReadOnlyList<string> GeometryIn(string html) => new[]
            {
                @"\bMath\b", @"\*\*", @"\b(sqrt|cbrt|hypot|pow|exp|log|sin|cos|tan|asin|acos|atan|atan2)\s*\(", @"(?i)matrix", @"\b(get(Screen)?CTM|getTotalLength|getPointAtLength|getBBox|isPointIn\w+)\b",
                @"(?i)\btransform", @"(?i)\b(rotate|skew[XY]?|scale)\s*[(:]", @"(?<![\w.])([\w.]+)\s*\*\s*\1(?![\w.])", @"\b(eval|Function|import|WebAssembly)\s*[(.]"
            }
            .SelectMany(pattern => Regex.Matches(html, pattern).Select(match => match.Value))
            .ToArray();

        // ================================================================ INV-10

        [Fact]
        public void INV10_LA_PAGINA_DICE_DE_DONDE_SALE()
        {
            var page = PageOnTest.Real;
            var origin = page.TextOf("procedencia");

            Assert.Equal(PageOnTest.CleanCode.Commit, page.TextOf("commit"));
            Assert.Equal("Ninguno: el código es el de ese commit.", page.TextOf("cambios"));
            Assert.Contains("Sistema de prueba 1.0", origin, StringComparison.Ordinal);
            Assert.Contains(".NET de prueba 8.0", origin, StringComparison.Ordinal);
            Assert.Contains("De un punto a su línea, 0.000000001 in. De un tramo recto a su arco, 0.001 in. Largo repetido, 0.0000001 in.", origin, StringComparison.Ordinal);

            var rows = page.Element("huellas").Descendants("tbody").Single().Elements("tr").Select(row => row.Elements().Select(PageOnTest.TextOf).ToArray()).ToArray();
            var expected = Enumerable.Range(1, 6).Select(number => (Piece: Piece(number).Fingerprint, Table: number))
                .Append((Piece: ControlComparison.PieceFingerprint, Table: 4)).ToArray();

            Assert.Equal(expected.Select(one => one.Piece), rows.Select(row => row[1]));
            Assert.Equal(expected.Select(one => "caso-" + one.Table + ".json"), rows.Select(row => row[2]));
            Assert.Equal(expected.Select(one => Table(one.Table).FileFingerprint), rows.Select(row => row[3]));
        }

        [Theory]
        [InlineData(CodeState.Changed, null, "Había cambios sin confirmar en el código. Esta página no se puede aprobar.")]
        [InlineData(CodeState.Unknown, "Git no está disponible", "No se pudo comprobar si había cambios sin confirmar: Git no está disponible. Esta página no se puede aprobar.")]
        public void INV10_DICE_SI_HABIA_CAMBIOS_SIN_CONFIRMAR_TAMBIEN_EN_LA_PORTADA(CodeState state, string reason, string said)
        {
            var page = new PageOnTest(PageWriter.Html(PageOnTest.Report with { Provenance = PageOnTest.CleanCode with { State = state, Reason = reason } }));

            Assert.Equal(said, page.TextOf("cambios"));
            Assert.Contains(said, page.TextOf("portada"), StringComparison.Ordinal);
            Assert.DoesNotContain("no se puede aprobar", PageOnTest.Real.Text, StringComparison.Ordinal);
        }

        [Fact]
        public void INV10_CADA_PIEZA_DICE_SU_DETALLE_Y_LO_QUE_AVISA_EL_MOTOR()
        {
            var pieces = Pieces.Cases.Append(Pieces.Control).ToArray();
            var sections = PageOnTest.Real.Root.Descendants("section").Where(section => (string)section.Attribute("class") == "pieza").ToArray();
            Assert.Equal(pieces.Select(piece => piece.Key.ToLowerInvariant()), sections.Select(section => (string)section.Attribute("data-pieza")));

            for (var i = 0; i < pieces.Length; i++)
            {
                var text = PageOnTest.TextOf(sections[i]);
                var notices = RackCadAdapter.Draw(pieces[i]).Notices;

                Assert.Contains("Largo geométrico " + pieces[i].Length.ToString(CultureInfo.InvariantCulture) + " in", text, StringComparison.Ordinal);
                Assert.Contains(pieces[i].Family == PieceFamily.Angle
                    ? "Esta página usa Simplified , con esquinas vivas. RackCad abre los ángulos en Tabulated , con curvas. Sus radios no se prueban aquí."
                    : "Esta página usa Tabulated , con los redondeos de la pieza.", text, StringComparison.Ordinal);

                // The engine has something to say about every piece but the W.
                Assert.Equal(i == 0, notices.Count == 0);
                Assert.All(notices, notice => Assert.Contains(notice.Message, text, StringComparison.Ordinal));
                Assert.Contains(i == 0
                    ? "El motor no da ningún aviso sobre esta pieza."
                    : "Estos avisos están escritos para secciones de AISC, y estas son inventadas.", text, StringComparison.Ordinal);
                Assert.Equal(pieces[i].Family == PieceFamily.Channel,
                    text.Contains("la punta dibujada del patín es viva, aunque el aviso hable de una redondeada", StringComparison.Ordinal));
            }

            // The channel is the one whose notice speaks of a rounded tip.
            Assert.Contains(RackCadAdapter.Draw(pieces[1]).Notices, notice => notice.Code == "SG_TOE_ROUNDING_NOT_PUBLISHED");
        }

        [Fact]
        public void INV10_CADA_VISTA_DICE_DESDE_QUE_LADO_SE_MIRA()
        {
            foreach (var drawing in PageOnTest.Real.Drawings)
            {
                var camera = drawing.Id.Split('_')[3];
                var view = Views.SingleOrDefault(one => one.Key == camera);

                Assert.Contains(view.Key != null
                    ? view.Side
                    : "Se mira desde " + (15 * int.Parse(camera.Replace("vuelta-", string.Empty), CultureInfo.InvariantCulture)) +
                        "°, contados desde +X hacia +Y, con la inclinación de la isométrica: Z hacia arriba.", drawing.Text, StringComparison.Ordinal);
            }

            // And the side it says is the one the engine looks from.
            Axes(DrawingView.Section, (1, 0, 0), (0, 1, 0), (0, 0, 1));
            Axes(DrawingView.LongitudinalX, (0, 0, 1), (0, 1, 0), (-1, 0, 0));
            Axes(DrawingView.LongitudinalY, (0, 0, 1), (1, 0, 0), (0, 1, 0));
            Axes(DrawingView.Isometric, (-1 / Math.Sqrt(2), 1 / Math.Sqrt(2), 0), (-1 / Math.Sqrt(6), -1 / Math.Sqrt(6), 2 / Math.Sqrt(6)), (1 / Math.Sqrt(3), 1 / Math.Sqrt(3), 1 / Math.Sqrt(3)));

            static void Axes(DrawingView view, (double, double, double) right, (double, double, double) up, (double, double, double) from)
            {
                var camera = RackCadAdapter.Camera(view);
                Close(camera.Right, right);
                Close(camera.Up, up);
                Close(camera.From, from);
            }
        }

        [Theory]
        [MemberData(nameof(CasesAndViews), MemberType = typeof(VisorTestSupport))]
        public void INV10_CADA_VISTA_CON_TABLA_DA_SU_RESULTADO_Y_SUS_DIFERENCIAS(int number, DrawingView view)
        {
            var drawing = PageOnTest.Real.Drawing(OwnId(number, Views.Single(one => one.View == view).Key));
            var expected = ReferenceComparison.Compare(Piece(number), Table(number)).Views.Single(one => one.View == view);

            Assert.Equal("Coincide", drawing.Verdict);
            Assert.Equal(expected.Roles.Select(role => new[]
            {
                Capitalised(VisorNames.Of(role.Role)), Whole(role.TableCount), Whole(role.EngineCount), Four(role.RepeatedLength), Four(role.Difference.Value), "Cumple"
            }), drawing.Differences);
            Assert.Contains("Un contorno con redondeos da hasta 0.0010 sin que haya error", drawing.Text, StringComparison.Ordinal);
        }

        [Fact]
        public void INV10_SI_FALTA_UN_PAPEL_LO_DICE_Y_NO_DA_DISTANCIA()
        {
            var report = PageOnTest.Report;
            var drawing = report.Cases[3].Drawings.First(one => one.Comparison != null);
            var withoutHole = drawing.Strokes.Where(stroke => stroke.Role != StrokeRole.Hole).ToArray();
            var withExtra = drawing.Strokes.Append(new DrawnStroke(StrokeRole.LongLine, false, new[] { new DrawingPoint(0, 0), new DrawingPoint(1, 0) })).ToArray();

            foreach (var (strokes, role, said) in new[] { (withoutHole, "Hueco", "RackCad no lo dibuja"), (withExtra, "Línea larga", "No está en la tabla") })
            {
                var changed = drawing with { Strokes = strokes, Comparison = ComparisonRule.Compare(DrawingView.Section, drawing.Table, strokes) };
                var page = new PageOnTest(PageWriter.Html(Replace(report, 3, drawing, changed))).Drawing("caso-4_0_no_seccion");

                Assert.Equal("No coincide", page.Verdict);
                Assert.Equal(said, page.Differences.Single(row => row[0] == role)[4]);
            }
        }

        // ================================================================ INV-17 and INV-18

        [Fact]
        public void INV18_SOLO_HAY_RESULTADO_DONDE_HAY_TABLA()
        {
            var page = PageOnTest.Real;
            var own = Enumerable.Range(1, 6).SelectMany(number => Views.Select(view => OwnId(number, view.Key))).ToHashSet();
            var cases = page.Drawings.Where(drawing => !drawing.Id.StartsWith("control", StringComparison.Ordinal)).ToArray();

            Assert.Equal(336, cases.Length);
            Assert.Equal(own, cases.Where(drawing => drawing.Verdict == "Coincide").Select(drawing => drawing.Id).ToHashSet());

            var inspected = cases.Where(drawing => !own.Contains(drawing.Id)).ToArray();
            Assert.Equal(312, inspected.Length);

            foreach (var drawing in inspected)
            {
                Assert.Equal("Sin tabla, solo inspección", drawing.Verdict);
                Assert.DoesNotContain("oincide", drawing.Text, StringComparison.Ordinal);
                Assert.Empty(drawing.Differences);
                Assert.Null(drawing.Table);

                var repeated = VisorNames.AllRoles.Sum(role => ComparisonRule.RepeatedLength(EngineStrokes(drawing.Id).Where(stroke => stroke.Role == role)));
                Assert.Equal(Four(repeated), drawing.Repeated);
                Assert.True(repeated > 1e-7 == drawing.WarnsOfTheKnownDefect, drawing.Id + ": repite " + repeated + " in y " + (drawing.WarnsOfTheKnownDefect ? "avisa" : "no avisa"));
            }

            // The cover counts the 24 and no other.
            Assert.Equal("Coinciden 24 de 24 comparaciones.", page.TextOf("resultado"));
            Assert.Equal(own, page.Element("comparaciones").Descendants("button").Select(cell => (string)cell.Attribute("data-ir")).ToHashSet());
            Assert.All(page.Element("comparaciones").Descendants("button"), cell => Assert.Equal("Coincide", PageOnTest.TextOf(cell)));
        }

        /// <summary>The notice comes from the length each drawing repeats, whichever drawing it is.</summary>
        [Theory]
        [InlineData(3.0, true, "3.0000")]
        [InlineData(2e-7, true, "0.0000002")]
        [InlineData(5e-8, false, "0.0000")]
        [InlineData(0.0, false, "0.0000")]
        public void INV18_EL_AVISO_SALE_DEL_LARGO_REPETIDO_Y_DE_NADA_MAS(double repeated, bool warns, string shown)
        {
            var report = PageOnTest.Report;

            // One that repeats nothing and one that does, so that no list of drawings can pass for the measurement.
            foreach (var (number, rotation, mirrored, view) in new[] { (3, 180, true, DrawingView.LongitudinalX), (6, 0, false, DrawingView.Isometric) })
            {
                var id = Id(number, rotation, mirrored, Views.Single(one => one.View == view).Key);
                var drawing = report.Cases[number - 1].Drawings.Single(one => one.Camera.View == view && one.Posture == new Posture(rotation, mirrored));
                var line = new DrawnStroke(StrokeRole.LongLine, false, new[] { new DrawingPoint(0, 0), new DrawingPoint(10, 0) });
                var second = new DrawnStroke(StrokeRole.LongLine, false, new[] { new DrawingPoint(10 - repeated, 0), new DrawingPoint(20, 0) });
                var page = new PageOnTest(PageWriter.Html(Replace(report, number - 1, drawing, drawing with { Strokes = new[] { line, second } }))).Drawing(id);

                Assert.Equal(2, page.Strokes.Count);
                Assert.Equal(shown, page.Repeated);
                Assert.Equal(warns, page.WarnsOfTheKnownDefect);
                Assert.Equal("Sin tabla, solo inspección", page.Verdict);
            }
        }

        /// <summary>P-08 on the page: the control always carries its label and never counts.</summary>
        [Fact]
        public void INV18_EL_CONTROL_LLEVA_SU_ROTULO_Y_NO_CUENTA()
        {
            var control = PageOnTest.Real.Drawings.Where(drawing => drawing.Id.StartsWith("control", StringComparison.Ordinal)).ToArray();

            Assert.Equal(4, control.Length);
            Assert.All(control, drawing => Assert.Equal("Control: tiene que dar diferencias", drawing.Verdict));
            Assert.All(control, drawing => Assert.DoesNotContain("oincide", drawing.Text, StringComparison.Ordinal));
            Assert.Equal("Control: tiene que dar diferencias. Las da, y son las previstas. No cuenta como comparación aprobada.", PageOnTest.Real.TextOf("control"));

            // The figures of the design (§9, OV-07).
            Assert.Equal(new[]
            {
                "control-1_0_no_seccion Hueco 0.0350", "control-1_0_no_longitudinal-x Línea larga del hueco 0.0350", "control-1_0_no_longitudinal-y Línea larga del hueco 0.0350",
                "control-1_0_no_isometrica Perfil del extremo del hueco 0.0349", "control-1_0_no_isometrica Línea larga del hueco 0.0286"
            }, control.SelectMany(drawing => drawing.Differences.Where(row => row[5] == "No cumple").Select(row => drawing.Id + " " + row[0] + " " + row[4])));
        }

        [Fact]
        public void INV17_UNA_DIFERENCIA_SE_VE_EN_SU_VISTA_Y_EN_LA_PORTADA_Y_EL_PROGRAMA_TERMINA_CON_ERROR()
        {
            using (var folder = new TemporaryFolder())
            {
                // The same piece with a table that says something else: one corner of one view, half an inch away.
                var tables = folder.CopyOfTheTables();
                var file = Path.Combine(tables, "caso-3.json");
                var table = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file));
                var corner = table["vistas"][0]["trazos"][0]["puntos"][0]["v"];
                Assert.Equal("-2", (string)corner["num"]);
                corner["num"] = "-2.5";
                File.WriteAllText(file, table.ToJsonString());

                var run = Run(folder, setup => setup with { TableDirectory = tables });
                Assert.Equal(1, run.Code);
                Assert.Contains("No coincide: Caso 3 · Ángulo, Sección.", run.Error, StringComparison.Ordinal);
                Assert.Contains("Coinciden 23 de 24 comparaciones.", run.Output, StringComparison.Ordinal);

                var page = new PageOnTest(File.ReadAllText(run.Page));
                Assert.Equal("No coincide", page.Drawing("caso-3_0_no_seccion").Verdict);
                Assert.Equal(23, page.Drawings.Count(drawing => drawing.Verdict == "Coincide"));
                Assert.Equal("No coincide: fallan 1 de 24 comparaciones. Esta página no se puede aprobar.", page.TextOf("resultado"));
                Assert.Equal("caso-3_0_no_seccion", (string)page.Element("comparaciones").Descendants("button").Single(cell => PageOnTest.TextOf(cell) == "No coincide").Attribute("data-ir"));
            }
        }

        [Fact]
        public void INV17_SI_EL_CONTROL_NO_DA_LO_PREVISTO_LA_PORTADA_LO_DICE_Y_NO_SE_DA_POR_BUENA()
        {
            var comparison = ReferenceComparison.Run(TableFolder);
            // As if the engine drew the tube of case 4 when it is asked for the one of the control: everything would match.
            var idle = comparison.Control.With(comparison.Cases[3].Views);
            Assert.False(idle.BehavesAsForeseen);

            var report = PageOnTest.Report with { ControlProblems = idle.Problems };
            var page = new PageOnTest(PageWriter.Html(report));

            Assert.False(report.IsClean);
            Assert.True(PageOnTest.Report.IsClean);
            Assert.StartsWith("Control: tiene que dar diferencias. No da las previstas", page.TextOf("control"), StringComparison.Ordinal);
            Assert.All(idle.Problems, problem => Assert.Contains(problem, page.TextOf("portada"), StringComparison.Ordinal));
        }

        // ================================================================ INV-11, INV-12 and INV-13

        [Fact]
        public void INV11_LA_PAGINA_NO_LLEVA_DATOS_AJENOS()
        {
            using (var folder = new TemporaryFolder())
            {
                // With the provenance of this very computer, which is where a name could get in.
                var run = Run(folder);
                Assert.Equal(0, run.Code);

                var html = File.ReadAllText(run.Page);
                Assert.Empty(Intruders(html, Environment.UserName, Environment.MachineName, RepoRoot, folder.Path));
                Assert.Contains("<svg", html, StringComparison.Ordinal);
            }

            Assert.NotEmpty(Intruders("<p>C:\\Users\\alguien</p>"));
            Assert.NotEmpty(Intruders("<p>/home/alguien/visor</p>"));
            Assert.NotEmpty(Intruders("<p>\\\\servidor\\planos</p>"));
            Assert.NotEmpty(Intruders("<a href=\"https://ejemplo.com\">x</a>"));
            Assert.NotEmpty(Intruders("<img src=\"logo.png\" />"));
            Assert.NotEmpty(Intruders("a { background: url(fondo.png); }"));
            Assert.NotEmpty(Intruders("<p>alguien@ejemplo.com</p>"));
            Assert.NotEmpty(Intruders("<p>en EQUIPO-7</p>", "equipo-7"));
            Assert.NotEmpty(Intruders("<p>Peso: 12 lb/ft</p>"));
        }

        private static IReadOnlyList<string> Intruders(string html, params string[] names) => new[]
            {
                @"\b[A-Za-z]:[\\/]", @"\\\\\w", @"/(home|Users|tmp|var|mnt|root|opt)/", @"(?i)\b(https?|file|ftp|wss?):", @"//[\w-]+\.\w", @"(?i)\bwww\.",
                @"[\w.+-]+@[\w-]+\.\w", @"(?i)\s(src|href|srcset|data|action)\s*=", @"(?i)url\s*\(", @"@import", @"(?i)<(link|img|iframe|object|embed|base|audio|video)\b",
                @"\b(fetch|XMLHttpRequest|WebSocket|EventSource|sendBeacon|localStorage|sessionStorage|indexedDB)\b", @"(?i)\bpeso\b|\blb\b|\blb/ft\b|\bkg\b"
            }
            .Concat(names.Select(name => @"(?i)(?<!\w)" + Regex.Escape(name) + @"(?!\w)"))
            .SelectMany(pattern => Regex.Matches(html, pattern).Select(match => match.Value))
            .ToArray();

        [Theory]
        [InlineData("de-DE", "-1,5")]
        [InlineData("sv-SE", "\u22121,5")]
        public void INV12_EL_IDIOMA_DEL_EQUIPO_NO_CAMBIA_NADA(string culture, string looksLike)
        {
            var before = CultureInfo.CurrentCulture;
            var beforeUi = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);
                Assert.Equal(looksLike, (-1.5).ToString(CultureInfo.CurrentCulture));
                var there = PageWriter.Html(PageOnTest.NewReport());

                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
                Assert.True(there == PageWriter.Html(PageOnTest.NewReport()), "La página cambia con el idioma " + culture);
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
                CultureInfo.CurrentUICulture = beforeUi;
            }
        }

        [Fact]
        public void INV13_DOS_GENERACIONES_DAN_EL_MISMO_ARCHIVO()
        {
            using (var one = new TemporaryFolder())
            using (var other = new TemporaryFolder())
            {
                var first = File.ReadAllBytes(Run(one).Page);
                Assert.True(first.SequenceEqual(File.ReadAllBytes(Run(other).Page)));

                // A date without seconds would pass the comparison above.
                var page = new PageOnTest(System.Text.Encoding.UTF8.GetString(first));
                Assert.DoesNotMatch(@"\b(19|20)\d\d-\d\d-\d\d\b|\b\d{1,2}/\d{1,2}/\d{2,4}\b|\b\d{1,2}:\d\d\b", page.Text);
            }
        }

        // ================================================================ INV-14

        [Fact]
        public void INV14_LA_VUELTA_DE_CAMARA_ES_LA_DEL_DISENO()
        {
            for (var step = 0; step < 24; step++)
            {
                var camera = RackCadAdapter.TurnCamera(step);
                var degrees = 15.0 * step;

                // The axis is the Z of the world and the tilt never changes: 35.2644 degrees over the XY plane.
                Assert.Equal(1.0 / Math.Sqrt(3.0), camera.From.Z, 9);
                Assert.Equal(35.2644, Math.Asin(camera.From.Z) * 180.0 / Math.PI, 4);
                Assert.Equal(1.0, Math.Sqrt(Square(camera.From.X) + Square(camera.From.Y) + Square(camera.From.Z)), 9);

                // From +X towards +Y.
                Assert.Equal(Math.Cos(degrees * Math.PI / 180.0) * Math.Sqrt(2.0 / 3.0), camera.From.X, 9);
                Assert.Equal(Math.Sin(degrees * Math.PI / 180.0) * Math.Sqrt(2.0 / 3.0), camera.From.Y, 9);

                // +Z points up in the picture, and the horizontal is level.
                Assert.Equal(0.0, camera.Right.Z, 9);
                Assert.Equal(Math.Sqrt(2.0 / 3.0), camera.Up.Z, 9);
            }

            // Four of them without any formula: from +X, +Y, −X and −Y.
            Close(RackCadAdapter.TurnCamera(0).Right, (0, 1, 0));
            Close(RackCadAdapter.TurnCamera(6).Right, (-1, 0, 0));
            Close(RackCadAdapter.TurnCamera(12).Right, (0, -1, 0));
            Close(RackCadAdapter.TurnCamera(18).Right, (1, 0, 0));
        }

        /// <summary>The step the page announces is the one it draws. The corners are projected here, without the camera of the viewer.</summary>
        [Theory]
        [MemberData(nameof(CaseNumbers))]
        public void INV14_CADA_PASO_SE_DIBUJA_CON_SU_CAMARA(int number)
        {
            var corners = RackCadAdapter.Draw(Pieces.Cases[number - 1]).Corners;
            var world = corners.Select(corner => corner.Start).Concat(corners.Select(corner => corner.End)).ToArray();

            for (var step = 0; step < 24; step++)
            {
                var (cos, sin) = (Math.Cos(step * Math.PI / 12.0), Math.Sin(step * Math.PI / 12.0));
                var expected = world.Select(point => new DrawingPoint(
                    (point.Y * cos) - (point.X * sin),
                    (((point.X * cos) + (point.Y * sin)) / Math.Sqrt(3.0)) - (point.Z * Math.Sqrt(2.0 / 3.0)))).ToArray();
                var page = PageOnTest.Real.Drawing(OwnId(number, "vuelta-" + step));

                Assert.Equal(expected.Length, page.Corners.Count);
                Assert.All(Enumerable.Range(0, expected.Length), i => Assert.InRange(Gap(expected[i], page.Corners[i]), 0.0, 1e-9));

                // And the lines are where the corners are: the long ones end in them and the end profiles go through all of them. Where the
                // section is seen on edge, its profile is a single line and the corners are along it.
                bool IsProfile(StrokeOnPage stroke) => stroke.Role == StrokeRole.EndProfile || stroke.Role == StrokeRole.EndProfileHole;
                Assert.All(page.Strokes.Where(stroke => !IsProfile(stroke)).SelectMany(stroke => stroke.Points),
                    end => Assert.Contains(expected, corner => Gap(corner, end) <= 1e-9));
                var profiles = page.Strokes.Where(IsProfile).Select(stroke => new DrawnStroke(stroke.Role, stroke.IsClosed, stroke.Points)).ToArray();
                Assert.All(expected, corner => Assert.InRange(profiles.Min(profile => Gap(corner, profile)), 0.0, 1e-9));
            }
        }

        [Fact]
        public void INV14_EL_PASO_3_USA_LOS_EJES_DE_LA_ISOMETRICA()
        {
            var step = RackCadAdapter.TurnCamera(3);
            var isometric = RackCadAdapter.Camera(DrawingView.Isometric);

            Close(step.Right, (isometric.Right.X, isometric.Right.Y, isometric.Right.Z));
            Close(step.Up, (isometric.Up.X, isometric.Up.Y, isometric.Up.Z));
            Close(step.From, (isometric.From.X, isometric.From.Y, isometric.From.Z));
        }

        // ================================================================ INV-20

        [Fact]
        public void INV20_SI_EL_MOTOR_RECHAZA_UNA_PIEZA_NO_HAY_PAGINA_Y_SE_DICE_CUAL()
        {
            using (var folder = new TemporaryFolder())
            {
                var run = Run(folder, setup => setup with
                {
                    Cases = setup.Cases.Select(piece => piece.Key == "CASO-3" ? piece with { Thickness = 40 } : piece).ToArray()
                });

                Assert.Equal(2, run.Code);
                Assert.Contains("No hay página.", run.Error, StringComparison.Ordinal);
                Assert.Contains("El motor rechaza la pieza CASO-3", run.Error, StringComparison.Ordinal);
                Assert.Empty(folder.Files);
            }
        }

        [Fact]
        public void INV20_SI_GIT_NO_ESTA_LA_PAGINA_SE_GENERA_Y_LO_DICE()
        {
            using (var folder = new TemporaryFolder())
            {
                var run = Run(folder, setup => setup with { GitCommand = "git-que-no-existe" });

                Assert.Equal(0, run.Code);
                Assert.Contains("No se pudo comprobar si había cambios sin confirmar: Git no está disponible.",
                    new PageOnTest(File.ReadAllText(run.Page)).TextOf("cambios"), StringComparison.Ordinal);
                Assert.Contains("sin comprobar: Git no está disponible", run.Output, StringComparison.Ordinal);
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void INV20_UN_FALLO_A_MITAD_DE_LA_ESCRITURA_NO_DEJA_NADA_A_MEDIAS(bool thereWasOne)
        {
            using (var folder = new TemporaryFolder())
            {
                var path = folder.File("visor.html");

                if (thereWasOne)
                {
                    File.WriteAllText(path, "la página anterior");
                }

                Assert.Throws<IOException>(() => PageFile.Write(path, stream =>
                {
                    stream.Write(new byte[100000]);
                    stream.Flush();
                    throw new IOException("Se acabó el disco.");
                }));

                Assert.Equal(thereWasOne ? new[] { path } : Array.Empty<string>(), folder.Files);
                Assert.True(!thereWasOne || File.ReadAllText(path) == "la página anterior");

                PageFile.Write(path, stream => stream.Write(new byte[] { 65, 66 }));
                Assert.Equal("AB", File.ReadAllText(path));
                Assert.Equal(new[] { path }, folder.Files);
            }
        }

        [Theory]
        [InlineData("--ayuda")]
        [InlineData("uno.html", "dos.html")]
        [InlineData(" ")]
        public void EL_PROGRAMA_NO_HACE_NADA_CON_ARGUMENTOS_QUE_NO_ENTIENDE(params string[] arguments)
        {
            var error = new StringWriter();

            Assert.Equal(3, VisorCommand.Run(arguments, TextWriter.Null, error, () => throw new InvalidOperationException("No tenía que empezar.")));
            Assert.Contains("Uso:", error.ToString(), StringComparison.Ordinal);
        }

        // ================================================================ helpers

        private static (int Code, string Page, string Output, string Error) Run(TemporaryFolder folder, Func<VisorSetup, VisorSetup> change = null)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var page = folder.File("visor.html");
            var code = VisorCommand.Run(new[] { page }, output, error, () => (change ?? (setup => setup))(VisorSetup.Default()));

            return (code, page, output.ToString(), error.ToString());
        }

        private static VisorReport Replace(VisorReport report, int number, ReportDrawing old, ReportDrawing changed) => report with
        {
            Cases = report.Cases.Select((piece, i) => i != number ? piece : piece with
            {
                Drawings = piece.Drawings.Select(drawing => ReferenceEquals(drawing, old) ? changed : drawing).ToArray()
            }).ToArray()
        };

        private static IReadOnlyList<DrawnStroke> EngineStrokes(string id)
        {
            var parts = id.Split('_');
            var spec = Pieces.Cases[parts[0][5] - '1'];

            if (parts[3].StartsWith("vuelta-", StringComparison.Ordinal))
            {
                return RackCadAdapter.Turn(spec)[int.Parse(parts[3].Substring(7), CultureInfo.InvariantCulture)].Strokes;
            }

            return RackCadAdapter.Draw(spec with { RotationDegrees = PageOnTest.Number(parts[1]), Mirrored = parts[2] == "si" })
                .Drawing(Views.Single(view => view.Key == parts[3]).View);
        }

        private static string Id(int number, int rotation, bool mirrored, string camera) => "caso-" + number + "_" + rotation + "_" + (mirrored ? "si" : "no") + "_" + camera;

        /// <summary>Cases 5 and 6 are mirrored and turned 90 degrees; the other four, as they come (§2 of the design).</summary>
        private static string OwnPosture(int number) => number >= 5 ? "90_si" : "0_no";

        private static string OwnId(int number, string camera) => "caso-" + number + "_" + OwnPosture(number) + "_" + camera;

        private static string[] Strings(JsonElement array) => array.EnumerateArray().Select(item => item.GetString()).ToArray();

        private static string Four(double value) => value.ToString("0.0000", CultureInfo.InvariantCulture);

        private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Capitalised(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        private static double Square(double value) => value * value;

        private static void Close(WorldPoint point, (double X, double Y, double Z) expected)
        {
            Assert.InRange(Math.Abs(point.X - expected.X), 0.0, 1e-9);
            Assert.InRange(Math.Abs(point.Y - expected.Y), 0.0, 1e-9);
            Assert.InRange(Math.Abs(point.Z - expected.Z), 0.0, 1e-9);
        }
    }
}
