using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using RackCad.StructuralSections.Visor;
using Xunit;
using Xunit.Abstractions;
using static RackCad.Tests.VisorTestSupport;

namespace RackCad.Tests
{
    /// <summary>
    /// I-93 G2 — the engine against a table written apart from it, by hand, from the measures and the standards. Obligations INV-01, 03, 04,
    /// 06, 08, 09 and 19 of <c>docs/initiatives/I-93-freeze.md</c> §8.
    ///
    /// <para>If INV-01 goes red, the table is NOT to be adjusted to the engine: it only changes through its own review and a new amendment
    /// (§5.2, point 8).</para>
    /// </summary>
    public class VisorReferenceTests
    {
        private const double Tolerance = 1e-9;

        private readonly ITestOutputHelper _output;

        public VisorReferenceTests(ITestOutputHelper output)
        {
            _output = output;
        }

        // ================================================================ INV-01

        [Theory]
        [MemberData(nameof(CasesAndViews), MemberType = typeof(VisorTestSupport))]
        public void INV01_EL_MOTOR_COINCIDE_CON_LA_TABLA(int number, DrawingView view)
        {
            var comparison = ReferenceComparison.Compare(Piece(number), Table(number)).Views.Single(one => one.View == view);
            var description = Describe("CASO-" + number, comparison);

            _output.WriteLine(RuntimeInformation.OSDescription + " · " + RuntimeInformation.FrameworkDescription);
            _output.WriteLine(description);

            Assert.True(comparison.Matches, description);
        }

        [Fact]
        public void INV01_SON_24_COMPARACIONES_Y_COINCIDEN_LAS_24()
        {
            var result = ReferenceComparison.Run(TableFolder);

            Assert.Equal(24, result.Compared);
            Assert.Equal(24, result.Matching);
        }

        /// <summary>A contour with roundings shows up to 0.0010 because the engine draws arcs with straight pieces; everything else, 0.</summary>
        [Fact]
        public void INV01_LA_DIFERENCIA_QUE_SE_ENSENA_ES_CERO_SALVO_EN_LOS_REDONDEOS()
        {
            var shown = ReferenceComparison.Run(TableFolder).Cases.SelectMany(one => one.Views.SelectMany(view => view.Roles.Select(role => new
            {
                Where = one.Piece.Key + " " + VisorNames.Of(view.View) + " " + VisorNames.Of(role.Role),
                role.Difference,
                HasArcs = one.Table.In(view.View).Any(stroke => stroke.Role == role.Role && stroke.Sides.Any(side => side.Arc != null))
            }))).ToArray();

            Assert.Contains(shown, role => role.HasArcs);
            Assert.All(shown, role => Assert.True(
                role.Difference <= (role.HasArcs ? 0.00101 : 0.00001), role.Where + ": " + role.Difference));
        }

        // ================================================================ INV-03

        [Theory]
        [InlineData(1, 16)]
        [InlineData(2, 10)]
        [InlineData(3, 6)]
        [InlineData(4, 16)]
        [InlineData(5, 6)]
        [InlineData(6, 6)]
        public void INV03_CADA_ESQUINA_CONSERVA_SU_NOMBRE(int number, int count)
        {
            var drawn = Piece(number).Corners;
            var table = Table(number).Corners;

            Assert.Equal(count, drawn.Count);
            Assert.Equal(table.Select(corner => corner.Name).OrderBy(name => name), drawn.Select(corner => corner.Name).OrderBy(name => name));

            foreach (var expected in table)
            {
                var actual = drawn.Single(corner => corner.Name == expected.Name);

                Assert.Equal(expected.IsHole, actual.IsHole);
                Assert.True(Gap(expected.Section, actual.Section) <= Tolerance, expected.Name + " no está en su sitio en la sección");
                Assert.True(RackCadAdapter.RealDistance(expected.Start, actual.Start) <= Tolerance, expected.Name + " no está en su sitio en z = 0");
                Assert.True(RackCadAdapter.RealDistance(expected.End, actual.End) <= Tolerance, expected.Name + " no está en su sitio en el otro extremo");
            }
        }

        // ================================================================ INV-04

        [Theory]
        [MemberData(nameof(CasesAndViews), MemberType = typeof(VisorTestSupport))]
        public void INV04_LA_ESQUINA_QUE_SE_MIDE_ESTA_EN_EL_DIBUJO(int number, DrawingView view)
        {
            var piece = Piece(number);
            var drawing = piece.Drawing(view);

            foreach (var corners in piece.Corners.GroupBy(corner => corner.IsHole))
            {
                var starts = corners.Select(corner => corner.In(view).Start).ToArray();
                var ends = corners.Select(corner => corner.In(view).End).ToArray();

                if (drawing.Any(stroke => stroke.Role == StrokeRole.Contour))
                {
                    // Seen from the front: both ends of the piece fall on the only contour there is.
                    var contour = Assert.Single(drawing, stroke => stroke.Role == (corners.Key ? StrokeRole.Hole : StrokeRole.Contour));
                    Assert.All(starts.Concat(ends), point => Assert.True(Gap(point, contour) <= Tolerance));
                }
                else if (drawing.Any(stroke => stroke.Role == StrokeRole.EndProfile && stroke.IsClosed))
                {
                    // Isometric: each end has a profile of its own, and all its corners fall on that one and not on the other.
                    var profiles = drawing.Where(stroke => stroke.Role == (corners.Key ? StrokeRole.EndProfileHole : StrokeRole.EndProfile)).ToArray();
                    var atStart = Assert.Single(profiles, profile => starts.All(point => Gap(point, profile) <= Tolerance));
                    var atEnd = Assert.Single(profiles, profile => ends.All(point => Gap(point, profile) <= Tolerance));
                    Assert.NotSame(atStart, atEnd);
                }
                else
                {
                    // Seen from the side: each corner is the end of a line.
                    var tips = drawing.Where(stroke => stroke.Role == StrokeRole.LongLine || stroke.Role == StrokeRole.LongLineHole)
                        .SelectMany(stroke => new[] { stroke.Points[0], stroke.Points[stroke.Points.Count - 1] }).ToArray();
                    Assert.All(starts.Concat(ends), point => Assert.Contains(tips, tip => Gap(point, tip) <= Tolerance));
                }
            }
        }

        // ================================================================ INV-06

        [Fact]
        public void INV06_LA_DISTANCIA_REAL_ES_LA_DE_3D()
        {
            var tube = RackCadAdapter.Draw(Pieces.SharpTube);
            var from = tube.Corners.Single(corner => !corner.IsHole && Gap(corner.Section, new DrawingPoint(-2, -2)) <= Tolerance);
            var to = tube.Corners.Single(corner => !corner.IsHole && Gap(corner.Section, new DrawingPoint(2, 2)) <= Tolerance);

            Assert.Equal("PRUEBA-HSS-RECT-HSS_4X4_VIVO", tube.SectionId);
            Assert.Equal(6.9282, RackCadAdapter.RealDistance(from.Start, to.End), 4);

            // The same two corners are ONE point in the isometric: measuring there would say 0.
            Assert.Equal(0.0, RackCadAdapter.DrawingDistance(from.In(DrawingView.Isometric).Start, to.In(DrawingView.Isometric).End), 9);
        }

        // ================================================================ INV-08

        [Fact]
        public void INV08_EL_CONTROL_DA_LAS_DIFERENCIAS_PREVISTAS_Y_NINGUNA_OTRA()
        {
            var control = ControlComparison.Run(RackCadAdapter.Draw(Pieces.Control), Table(4));

            foreach (var view in control.Views)
            {
                _output.WriteLine(Describe(ControlComparison.Label, view));
            }

            Assert.Empty(control.Problems);
            Assert.True(control.BehavesAsForeseen);
            Assert.Equal("Control: tiene que dar diferencias", ControlComparison.Label);

            // The figures of the design (§6), written here again so that changing the ones in the code is noticed.
            var foreseen = new[]
            {
                (View: DrawingView.Section, Role: StrokeRole.Hole, Difference: 0.0350),
                (View: DrawingView.LongitudinalX, Role: StrokeRole.LongLineHole, Difference: 0.0350),
                (View: DrawingView.LongitudinalY, Role: StrokeRole.LongLineHole, Difference: 0.0350),
                (View: DrawingView.Isometric, Role: StrokeRole.LongLineHole, Difference: 0.0286),
                (View: DrawingView.Isometric, Role: StrokeRole.EndProfileHole, Difference: 0.0349)
            };

            var broken = control.Views.SelectMany(view => view.Roles.Where(role => !role.Matches).Select(role => (view.View, role.Role))).ToArray();
            Assert.Equal(foreseen.Select(one => (one.View, one.Role)).OrderBy(one => one), broken.OrderBy(one => one));

            foreach (var one in foreseen)
            {
                var role = control.Views.Single(view => view.View == one.View).Roles.Single(candidate => candidate.Role == one.Role);
                Assert.InRange(role.Difference.Value, one.Difference - 0.0001, one.Difference + 0.0001);
            }

            Assert.All(control.Views.SelectMany(view => view.Roles), role => Assert.Equal(role.TableCount, role.EngineCount));
        }

        [Fact]
        public void INV08_LAS_ESQUINAS_DEL_HUECO_DEL_CONTROL_SE_SEPARAN_LO_PREVISTO()
        {
            var control = RackCadAdapter.Draw(Pieces.Control);
            var table = Table(4);

            foreach (var corner in control.Corners)
            {
                var expected = table.Corners.Single(one => one.Name == corner.Name).Section;
                var section = Gap(corner.In(DrawingView.Section).Start, expected);
                var isometric = Gap(corner.In(DrawingView.Isometric).End, ArcPlane.Isometric(24).ToDrawing(expected.H, expected.V));

                Assert.Equal(corner.IsHole ? 0.0350 : 0.0, section, 4);
                Assert.Equal(corner.IsHole ? 0.0286 : 0.0, isometric, 4);
            }
        }

        [Fact]
        public void INV08_POR_LA_VIA_NORMAL_LA_PAREJA_DEL_CONTROL_SE_RECHAZA()
        {
            var error = Assert.Throws<VisorException>(() => ReferenceComparison.Compare(RackCadAdapter.Draw(Pieces.Control), Table(4)));

            Assert.Contains(ControlComparison.PieceFingerprint, error.Message, StringComparison.Ordinal);
            Assert.Contains(Table(4).PieceFingerprint, error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void INV08_POR_LA_VIA_DEL_CONTROL_SOLO_PASA_SU_PAREJA()
        {
            var control = RackCadAdapter.Draw(Pieces.Control);

            Assert.Throws<VisorException>(() => ControlComparison.Run(Piece(4), Table(4)));
            Assert.Throws<VisorException>(() => ControlComparison.Run(RackCadAdapter.Draw(Pieces.Control with { Thickness = 0.5 }), Table(4)));

            foreach (var number in new[] { 1, 2, 3, 5, 6 })
            {
                Assert.Throws<VisorException>(() => ControlComparison.Run(control, Table(number)));
            }
        }

        [Fact]
        public void INV08_EL_CONTROL_NO_CUENTA_COMO_COMPARACION_APROBADA()
        {
            var result = ReferenceComparison.Run(TableFolder);

            Assert.True(result.Control.BehavesAsForeseen);
            Assert.Equal(new[] { "CASO-1", "CASO-2", "CASO-3", "CASO-4", "CASO-5", "CASO-6" }, result.Cases.Select(one => one.Piece.Key));
            Assert.Equal(24, result.Compared);
            Assert.DoesNotContain(typeof(ControlComparison).GetProperties(), property => property.Name == nameof(ViewComparison.Matches));
        }

        // ================================================================ INV-09

        [Theory]
        [InlineData(1, "PRUEBA-W-W_10X6", "aecfd8bf07d74e7ccf650c1d8a2b02c431702ade16a5db4ab220d394d3c8865c")]
        [InlineData(2, "PRUEBA-C-C_8X3", "d2c41f06ba6dfca51b475ccebc2e804eebfeaec9cdf79bff9e501f564600435c")]
        [InlineData(3, "PRUEBA-L-L_6X4", "7fa80a4e551bfc9c09d07ebabdbad58b0c731ef1b0a906fc7cdb4c5c6449eb84")]
        [InlineData(4, "PRUEBA-HSS-RECT-HSS_8X4", "fc5a54e6d46f30e22b3009aee3075910da1781b8e09639c7638fa07dca2b0ff3")]
        [InlineData(5, "PRUEBA-L-L_6X4", "6156c448158fd05687ce0aef3466fdc979159f7dfda288dc978a5a9eb587d9d5")]
        [InlineData(6, "PRUEBA-L-L_6X4", "bb10c9a5f64178b0f53017a0e556a73eaa8035153f1439c747d72ab9dc2a9054")]
        public void INV09_LA_HUELLA_DE_CADA_PIEZA_ES_LA_DEL_DISENO_Y_LA_DE_SU_TABLA(int number, string sectionId, string fingerprint)
        {
            var piece = Piece(number);

            Assert.Equal(sectionId, piece.SectionId);
            Assert.Equal(fingerprint, piece.Fingerprint);
            Assert.Equal(fingerprint, Table(number).PieceFingerprint);
        }

        [Fact]
        public void INV09_LA_HUELLA_DEL_CONTROL_ES_LA_DEL_DISENO()
        {
            var control = RackCadAdapter.Draw(Pieces.Control);

            Assert.Equal("PRUEBA-HSS-RECT-HSS_8X4_CONTROL", control.SectionId);
            Assert.Equal("68edf507d8962327843612f16c0a8aad2982339052006f318a8b5795f04e05c7", control.Fingerprint);
        }

        [Fact]
        public void INV09_UNA_PIEZA_CON_CUALQUIER_DATO_CAMBIADO_SE_RECHAZA()
        {
            var angle = Pieces.Cases[5];
            var changed = new[]
            {
                (Number: 1, Piece: Pieces.Cases[0] with { Height = 10.001 }),
                (Number: 1, Piece: Pieces.Cases[0] with { KDesign = 1.24 }),
                (Number: 2, Piece: Pieces.Cases[1] with { CentroidX = 0.91 }),
                (Number: 3, Piece: Pieces.Cases[2] with { Detail = PieceDetail.Tabulated }),
                (Number: 3, Piece: Pieces.Cases[2] with { Height = 4, Width = 6 }),
                (Number: 4, Piece: Pieces.Cases[3] with { DesignWall = 0.5 }),
                (Number: 5, Piece: Pieces.Cases[4] with { Mirrored = false }),
                (Number: 5, Piece: Pieces.Cases[4] with { RotationDegrees = 270 }),
                (Number: 6, Piece: angle with { Length = 12.5 }),
                (Number: 6, Piece: angle with
                {
                    Placement = new PiecePlacement(new WorldPoint(8, 16, 33), angle.Placement.AxisX, angle.Placement.AxisY, angle.Placement.AxisZ)
                })
            };

            foreach (var one in changed)
            {
                var piece = RackCadAdapter.Draw(one.Piece);
                var error = Assert.Throws<VisorException>(() => ReferenceComparison.Compare(piece, Table(one.Number)));

                Assert.Contains("caso " + one.Number, error.Message, StringComparison.Ordinal);
                Assert.Contains(piece.Fingerprint, error.Message, StringComparison.Ordinal);
                Assert.Contains(Table(one.Number).PieceFingerprint, error.Message, StringComparison.Ordinal);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(6)]
        public void INV09_SI_FALTA_UN_ARCHIVO_DE_LA_TABLA_NO_HAY_RESULTADO(int missing)
        {
            var folder = Directory.CreateTempSubdirectory("rackcad-i93-");

            try
            {
                foreach (var number in Enumerable.Range(1, 6).Where(number => number != missing))
                {
                    File.WriteAllBytes(Path.Combine(folder.FullName, ReferenceTableReader.FileName(number)), TableBytes(number));
                }

                var error = Assert.Throws<VisorException>(() => ReferenceComparison.Run(folder.FullName));

                Assert.Contains("caso-" + missing + ".json", error.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(folder.FullName, error.Message, StringComparison.Ordinal);
            }
            finally
            {
                folder.Delete(recursive: true);
            }
        }

        public static TheoryData<string, string> BrokenTables => new TheoryData<string, string>
        {
            { "un papel desconocido en un trazo", "«línea oculta»" },
            { "un papel desconocido en el recuento", "«eje»" },
            { "una vista de menos", "«Isométrica»" },
            { "una vista repetida", "repite la vista" },
            { "un trazo de menos", "todos los trazos" },
            { "un trazo de menos con el total corregido", "número de trazos" },
            { "un lado de menos", "lados" },
            { "un punto de menos", "lados" },
            { "una esquina de menos", "esquinas" },
            { "un contorno cerrado a mano", "tiene que ser cerrado" },
            { "una línea marcada como cerrada", "tiene que ser abierto" },
            { "un arco sin sus datos", "arco" },
            { "una cifra con coma", "«1,5»" },
            { "un divisor desconocido", "«√3»" },
            { "la tabla de otro caso", "caso 4" },
            { "la pieza de otra tabla", "CASO-1" },
            { "otra forma de archivo", "forma" },
            { "la huella de la pieza cortada", "SHA-256" }
        };

        [Theory]
        [MemberData(nameof(BrokenTables))]
        public void INV09_UNA_TABLA_INCOMPLETA_O_CON_ALGO_DESCONOCIDO_SE_RECHAZA(string what, string message)
        {
            var root = JsonNode.Parse(TableBytes(4));
            var section = root["vistas"][0];
            var isometric = root["vistas"][3];
            var contour = section["trazos"][0];

            switch (what)
            {
                case "un papel desconocido en un trazo": contour["papel"] = "línea oculta"; break;
                case "un papel desconocido en el recuento": section["conteo_por_papel"]["eje"] = 0; break;
                case "una vista de menos": root["vistas"].AsArray().RemoveAt(3); break;
                case "una vista repetida": root["vistas"][2]["vista"] = "Longitudinal X"; break;
                case "un trazo de menos": isometric["trazos"].AsArray().RemoveAt(0); break;
                case "un trazo de menos con el total corregido":
                    isometric["trazos"].AsArray().RemoveAt(0);
                    isometric["total_trazos"] = 15;
                    break;
                case "un lado de menos": contour["lados"].AsArray().RemoveAt(7); break;
                case "un punto de menos": contour["puntos"].AsArray().RemoveAt(7); break;
                case "una esquina de menos": root["esquinas"].AsArray().RemoveAt(0); break;
                case "un contorno cerrado a mano":
                    var last = contour["puntos"].AsArray().Count;
                    contour["cerrado"] = false;
                    contour["puntos"].AsArray().Add(contour["puntos"][0].DeepClone());
                    contour["lados"][last - 1]["hasta_punto"] = last;
                    break;
                case "una línea marcada como cerrada":
                    root["vistas"][1]["trazos"].AsArray().Single(stroke => (string)stroke["id"] == "C4-LX-03")["cerrado"] = true;
                    break;
                case "un arco sin sus datos": contour["lados"][1]["arco"] = null; break;
                case "una cifra con coma": contour["puntos"][0]["h"]["num"] = "1,5"; break;
                case "un divisor desconocido": contour["puntos"][0]["h"]["div"] = "√3"; break;
                case "la tabla de otro caso": root["caso"] = 1; break;
                case "la pieza de otra tabla": root["pieza"]["clave_huella"] = "CASO-1"; break;
                case "otra forma de archivo": root["forma"] = "otra"; break;
                case "la huella de la pieza cortada": root["pieza"]["huella"] = "fc5a54e6"; break;
                default: throw new ArgumentOutOfRangeException(nameof(what), what, "Falta su caso.");
            }

            var error = Assert.Throws<VisorException>(() => ReferenceTableReader.Parse(Encoding.UTF8.GetBytes(root.ToJsonString()), 4));

            Assert.Contains("caso-4.json", error.Message, StringComparison.Ordinal);
            Assert.Contains(message, error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void INV09_UN_ARCHIVO_QUE_NO_ES_JSON_SE_RECHAZA()
        {
            var cut = TableBytes(3).Take(5000).ToArray();

            Assert.Contains("caso-3.json", Assert.Throws<VisorException>(() => ReferenceTableReader.Parse(cut, 3)).Message, StringComparison.Ordinal);
        }

        // ================================================================ INV-19

        /// <summary>The six fingerprints of amendment A-1. They only change with another review of the table and another amendment.</summary>
        [Theory]
        [InlineData(1, "5238d34f3c9ffff5b3e6357aa70bbbbccf8ad4485a84af8394843b0b0670291a")]
        [InlineData(2, "b5b77595fd44def4ba0c81c89357307d3207f537c8c4f68d625f4e88c3bfe649")]
        [InlineData(3, "225cd9967d300c49eba108cf9cab086bb6ab7223151fe1a090fb043b60a1c6bf")]
        [InlineData(4, "22969e5dc29e9c16b1a85567ec4e2093e9e982811bec6627b47efd2d03556764")]
        [InlineData(5, "a34943d81b7f385e42e800ea4ba6f8f39a2089293ccbb45886bc01fb47e6e96e")]
        [InlineData(6, "04677758fd43b901ab52a0900e27bf070d24a4d73437239e36ebed75c7695d83")]
        public void INV19_LA_TABLA_ES_LA_QUE_FIJA_LA_ENMIENDA_A1(int number, string fingerprint)
        {
            var content = TableBytes(number);

            Assert.Equal(fingerprint, Table(number).FileFingerprint);

            // With either line end, because Git may change them on Windows…
            var text = Encoding.UTF8.GetString(content).Replace("\r\n", "\n", StringComparison.Ordinal);
            Assert.Equal(fingerprint, ReferenceTableReader.Fingerprint(Encoding.UTF8.GetBytes(text)));
            Assert.Equal(fingerprint, ReferenceTableReader.Fingerprint(Encoding.UTF8.GetBytes(text.Replace("\n", "\r\n", StringComparison.Ordinal))));

            // …and with nothing else changed: one figure is enough.
            var at = text.IndexOf("\"num\": \"", StringComparison.Ordinal) + "\"num\": \"".Length;
            var altered = text.Insert(at, "1");
            Assert.NotEqual(fingerprint, ReferenceTableReader.Fingerprint(Encoding.UTF8.GetBytes(altered)));
        }

        [Fact]
        public void INV19_EN_LA_CARPETA_DE_LA_TABLA_SOLO_ESTAN_LOS_SEIS_ARCHIVOS()
        {
            Assert.Equal(
                new[] { "caso-1.json", "caso-2.json", "caso-3.json", "caso-4.json", "caso-5.json", "caso-6.json" },
                Directory.GetFileSystemEntries(TableFolder).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
        }
    }
}
