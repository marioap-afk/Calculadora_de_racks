using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.StructuralSections.Visor;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-93 G2, INV-02 — the rule sees what the distance does not. Everything here is made up on the spot: neither the engine nor the
    /// table takes part, so a mistake of theirs cannot hide one of the rule.
    ///
    /// <para>Each of the three conditions has at least one drawing that ONLY it rejects. Taking any of them away turns this red.</para>
    /// </summary>
    public class VisorComparisonRuleTests
    {
        private const double ArcRadius = 1.0;

        // ================================================================ what has to pass

        [Fact]
        public void INV02_UN_DIBUJO_CORRECTO_COINCIDE()
        {
            AssertMatches(LineTable(), Line(0, 10));
            AssertMatches(ContourTable(), Contour());
        }

        [Fact]
        public void INV02_NO_IMPORTA_POR_DONDE_EMPIEZA_NI_EN_QUE_SENTIDO_VA()
        {
            var points = Contour().Points;

            AssertMatches(LineTable(), Line(10, 0));
            AssertMatches(ContourTable(), new DrawnStroke(StrokeRole.Contour, true, points.Reverse()));
            AssertMatches(ContourTable(), new DrawnStroke(StrokeRole.Contour, true, points.Skip(7).Concat(points.Take(7))));
        }

        // ================================================================ 1. nothing extra

        /// <summary>Same number of strokes, everything covered and nothing repeated: only the first condition sees the tail.</summary>
        [Fact]
        public void INV02_UNA_LINEA_CON_COLA_SOLO_LA_VE_LA_PRIMERA_CONDICION()
        {
            var tail = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(0, 0), At(10, 0), At(10, 0.5) });

            AssertBreaks(LineTable(), new[] { tail }, RuleCondition.NothingExtra);
        }

        [Fact]
        public void INV02_UN_ARCO_CAMBIADO_POR_UNA_RECTA_NO_PASA()
        {
            var straight = new DrawnStroke(StrokeRole.Contour, true, new[] { At(0, 0), At(4, 0), At(4, 3), At(3, 4), At(0, 4) });
            var role = AssertBreaks(ContourTable(), new[] { straight },
                RuleCondition.NothingExtra, RuleCondition.NothingMissing, RuleCondition.NothingRepeatedOrSplit);

            // The chord is furthest from its arc in the middle.
            Assert.Equal(1.0 - Math.Sqrt(0.5), role.Difference.Value, 4);
        }

        [Theory]
        [InlineData(19, true)]
        [InlineData(17, false)]
        public void INV02_LA_CUERDA_DE_UN_ARCO_NO_SE_SEPARA_MAS_DE_UNA_MILESIMA(int steps, bool matches)
        {
            var separation = ArcRadius * (1.0 - Math.Cos(Math.PI / 4.0 / steps));
            Assert.Equal(matches, separation <= 0.001);

            Assert.Equal(matches, Compare(ContourTable(), Contour(steps)).Matches);
        }

        /// <summary>One billionth of an inch, sideways or past the end. Both at once count together.</summary>
        [Theory]
        [InlineData(0.9e-9, 0.0, true)]
        [InlineData(1.2e-9, 0.0, false)]
        [InlineData(0.0, 0.9e-9, true)]
        [InlineData(0.0, 1.2e-9, false)]
        [InlineData(0.9e-9, 0.9e-9, false)]
        public void INV02_UN_PUNTO_NO_SE_SALE_DE_SU_LINEA_MAS_DE_LA_TOLERANCIA(double sideways, double past, bool matches)
        {
            var moved = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(-past, sideways), At(10, sideways) });

            Assert.Equal(matches, Compare(LineTable(), moved).Matches);
        }

        // ================================================================ 2. nothing missing

        /// <summary>One stroke, on its line and with nothing repeated: only the second condition sees that it falls short.</summary>
        [Fact]
        public void INV02_UNA_LINEA_CORTA_SOLO_LA_VE_LA_SEGUNDA_CONDICION()
        {
            var role = AssertBreaks(LineTable(), new[] { Line(0, 6) }, RuleCondition.NothingMissing);

            Assert.Equal(4.0, role.Difference.Value, 5);
        }

        [Fact]
        public void INV02_UNA_LINEA_CON_UN_HUECO_NO_PASA()
        {
            var role = AssertBreaks(LineTable(), new[] { Line(0, 2.5), Line(7.5, 10) },
                RuleCondition.NothingMissing, RuleCondition.NothingRepeatedOrSplit);

            Assert.Equal(2.5, role.Difference.Value, 5);
        }

        [Theory]
        [InlineData(0.9e-9, true)]
        [InlineData(1.2e-9, false)]
        public void INV02_LO_QUE_FALTA_CUENTA_DESDE_LA_TOLERANCIA(double missing, bool covered)
        {
            bool Covers(params DrawnStroke[] engine) =>
                Compare(LineTable(), engine).Breaches.All(breach => breach.Condition != RuleCondition.NothingMissing);

            Assert.Equal(covered, Covers(Line(missing, 10)));
            Assert.Equal(covered, Covers(Line(0, 10 - missing)));
            Assert.Equal(covered, Covers(Line(0, 1), Line(1 + missing, 10)));
        }

        [Fact]
        public void INV02_UN_PAPEL_AUSENTE_O_CAMBIADO_NO_PASA()
        {
            var absent = ComparisonRule.Compare(DrawingView.Section, LineTable(), Array.Empty<DrawnStroke>());
            Assert.False(absent.Matches);
            Assert.Null(Assert.Single(absent.Roles).Difference);

            var changed = ComparisonRule.Compare(
                DrawingView.Section, LineTable(), new[] { new DrawnStroke(StrokeRole.LongLineHole, false, new[] { At(0, 0), At(10, 0) }) });
            Assert.Equal(new[] { StrokeRole.LongLine, StrokeRole.LongLineHole }, changed.Roles.Select(role => role.Role));
            Assert.All(changed.Roles, role => Assert.False(role.Matches));
            Assert.All(changed.Roles, role => Assert.Null(role.Difference));
        }

        // ================================================================ 3. nothing repeated or split

        /// <summary>The distance says 0 in the four of them: a repeated or split line is drawn over itself.</summary>
        [Fact]
        public void INV02_LO_REPETIDO_Y_LO_PARTIDO_SOLO_LO_VE_LA_TERCERA_CONDICION()
        {
            var cases = new (IReadOnlyList<ReferenceStroke> Table, DrawnStroke[] Engine, double Repeated)[]
            {
                (LineTable(), new[] { Line(0, 10), Line(10, 0) }, 10.0),
                (LineTable(), new[] { Line(0, 10), Line(0, 2.5) }, 2.5),
                (LineTable(), new[] { Line(0, 5), Line(5, 10) }, 0.0),
                (ContourTable(), new[] { Contour(), Contour() }, Perimeter)
            };

            foreach (var one in cases)
            {
                var role = AssertBreaks(one.Table, one.Engine, RuleCondition.NothingRepeatedOrSplit);

                Assert.Equal(one.Repeated, role.RepeatedLength, 9);
                Assert.True(role.Difference <= 0.00101);
            }
        }

        /// <summary>
        /// One stroke that reaches the end and comes back over itself. Nothing is extra or missing, so only the repeated length sees it. It
        /// must see it although the way back is a little tilted, as much as the first condition allows.
        /// </summary>
        [Theory]
        [InlineData(5e-8, 0.0, true)]
        [InlineData(2e-7, 0.0, false)]
        [InlineData(2e-6, 1e-14, false)]
        [InlineData(2e-4, 1e-12, false)]
        [InlineData(0.05, 9e-10, false)]
        [InlineData(0.2, 9e-10, false)]
        [InlineData(9.0, 9e-10, false)]
        public void INV02_UNA_LINEA_QUE_VUELVE_SOBRE_SI_MISMA_NO_PASA(double back, double tilt, bool matches)
        {
            var points = new[] { At(0, 0), At(10, 0), At(10 - back, tilt) };

            foreach (var stroke in new[] { points, points.Reverse().ToArray() }.Select(way => new DrawnStroke(StrokeRole.LongLine, false, way)))
            {
                var role = Compare(LineTable(), stroke);

                Assert.Equal(matches, role.Matches);
                Assert.Equal(back, role.RepeatedLength, 9);
                Assert.All(role.Breaches, breach => Assert.Equal(RuleCondition.NothingRepeatedOrSplit, breach.Condition));
            }
        }

        [Fact]
        public void INV02_UNA_LINEA_QUE_VUELVE_ENTERA_A_PASOS_CORTOS_NO_PASA()
        {
            var back = Enumerable.Range(1, 50).Select(step => At(10 - (0.2 * step), step % 2 == 0 ? 9e-10 : -9e-10));
            var stroke = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(0, 0), At(10, 0) }.Concat(back));

            Assert.Equal(10.0, AssertBreaks(LineTable(), new[] { stroke }, RuleCondition.NothingRepeatedOrSplit).RepeatedLength, 9);
        }

        /// <summary>In the isometric a contour looks smaller than it is: what it repeats is measured on the section.</summary>
        [Fact]
        public void INV02_LO_QUE_REPITE_UN_CONTORNO_SE_MIDE_EN_LA_SECCION()
        {
            var piece = VisorTestSupport.Piece(3);
            var outline = piece.Drawing(DrawingView.Isometric).Where(stroke => stroke.Role == StrokeRole.EndProfile).ToArray();
            var table = VisorTestSupport.Table(3).In(DrawingView.Isometric).Where(stroke => stroke.Role == StrokeRole.EndProfile).ToArray();

            var role = Assert.Single(ComparisonRule.Compare(DrawingView.Isometric, table, outline.Append(outline[0]).ToArray()).Roles);

            // The perimeter of a 6 × 4 angle. On the paper of the isometric it is less.
            Assert.Equal(20.0, role.RepeatedLength, 9);
            Assert.False(role.Matches);
        }

        [Fact]
        public void INV02_UN_CONTORNO_SIN_CERRAR_NO_PASA()
        {
            // The last side is missing…
            AssertBreaks(ContourTable(), new[] { new DrawnStroke(StrokeRole.Contour, false, Contour().Points) },
                RuleCondition.NothingMissing, RuleCondition.NothingRepeatedOrSplit);

            // …and coming back to the start by hand is not the same as being marked as closed.
            var byHand = new DrawnStroke(StrokeRole.Contour, false, Contour().Points.Append(Contour().Points[0]));
            AssertBreaks(ContourTable(), new[] { byHand }, RuleCondition.NothingRepeatedOrSplit);
        }

        [Fact]
        public void INV02_UN_CONTORNO_QUE_DA_DOS_VUELTAS_NO_PASA()
        {
            var twice = new DrawnStroke(StrokeRole.Contour, true, Contour().Points.Concat(Contour().Points));
            var role = AssertBreaks(ContourTable(), new[] { twice }, RuleCondition.NothingRepeatedOrSplit);

            Assert.Equal(Perimeter, role.RepeatedLength, 9);
        }

        [Fact]
        public void INV02_UNA_LINEA_MARCADA_COMO_CERRADA_NO_PASA()
        {
            var closed = new DrawnStroke(StrokeRole.LongLine, true, new[] { At(0, 0), At(10, 0) });
            var role = AssertBreaks(LineTable(), new[] { closed }, RuleCondition.NothingRepeatedOrSplit);

            Assert.Equal(10.0, role.RepeatedLength, 9);
        }

        // ================================================================ the figures on their own

        [Fact]
        public void INV02_EL_LARGO_REPETIDO_NO_DEPENDE_DEL_ORDEN()
        {
            var strokes = new[] { Line(0, 4), Line(3, 8), Line(1, 9), Line(6, 7) };

            // They cover from 0 to 9 and deliver 4 + 5 + 8 + 1.
            Assert.Equal(9.0, ComparisonRule.RepeatedLength(strokes), 9);
            Assert.Equal(9.0, ComparisonRule.RepeatedLength(strokes.Reverse()), 9);
            Assert.Equal(0.0, ComparisonRule.RepeatedLength(new[] { Line(0, 4), Line(4, 8) }), 9);

            // Two lines that cross, or run side by side, do not repeat each other.
            var across = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(2, -1), At(2, 1) });
            var beside = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(0, 0.01), At(4, 0.01) });
            Assert.Equal(0.0, ComparisonRule.RepeatedLength(new[] { Line(0, 4), across, beside }), 9);
        }

        [Fact]
        public void INV02_LA_DISTANCIA_SE_MIDE_EN_LOS_DOS_SENTIDOS_Y_A_LO_LARGO()
        {
            // A drawing with one line more, 3 in away: from the table to the engine alone it would be 0.
            var extra = new DrawnStroke(StrokeRole.LongLine, false, new[] { At(0, 3), At(10, 3) });
            Assert.Equal(3.0, StrokeDistance.Between(LineTable(), new[] { Line(0, 10), extra }).Value, 5);

            // The other way round, and with the furthest point in the middle of the line: at both ends it would be 0.
            Assert.Equal(4.0, StrokeDistance.Between(LineTable(), new[] { Line(0, 1), Line(9, 10) }).Value, 5);
        }

        /// <summary>
        /// The furthest point falls where one line stops being the nearest and another starts. From (x, 0) there are x inches to the first
        /// and (π − x)/√2 to the second, which goes at 45°: they are equal at x = π·(√2 − 1), and that is the distance.
        /// </summary>
        [Fact]
        public void INV02_LA_DISTANCIA_TIENE_EL_ERROR_QUE_PROMETE()
        {
            var table = new[]
            {
                new ReferenceStroke("A", StrokeRole.LongLine, false, new[] { new ReferenceSide(At(0, 0), At(0, -0.5), 0.5) }),
                new ReferenceStroke("B", StrokeRole.LongLine, false, new[] { new ReferenceSide(At(Math.PI, 0), At(Math.PI - 1.2, 1.2), 1.2) })
            };

            var shown = StrokeDistance.Between(table, new[] { Line(0, Math.PI) }).Value;

            Assert.InRange(shown - (Math.PI * (Math.Sqrt(2.0) - 1.0)), -0.00001, 0.00001);
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void INV02_UNA_COORDENADA_QUE_NO_ES_UN_NUMERO_SE_RECHAZA(double value)
        {
            Assert.Throws<VisorException>(() => new DrawnStroke(StrokeRole.LongLine, false, new[] { At(0, 0), At(value, 0) }));
        }

        [Fact]
        public void INV02_SIN_TABLA_NO_HAY_VEREDICTO()
        {
            Assert.Throws<VisorException>(() => ComparisonRule.Compare(DrawingView.Section, Array.Empty<ReferenceStroke>(), new[] { Line(0, 10) }));
        }

        // ================================================================ the made-up drawings

        /// <summary>A 4 × 4 square whose top right corner is rounded with radius 1.</summary>
        private const double Perimeter = 14.0 + (Math.PI / 2.0);

        private static IReadOnlyList<ReferenceStroke> LineTable() => new[]
        {
            new ReferenceStroke("L", StrokeRole.LongLine, false, new[] { new ReferenceSide(At(0, 0), At(10, 0), 10) })
        };

        private static IReadOnlyList<ReferenceStroke> ContourTable() => new[]
        {
            new ReferenceStroke("C", StrokeRole.Contour, true, new[]
            {
                new ReferenceSide(At(0, 0), At(4, 0), 4),
                new ReferenceSide(At(4, 0), At(4, 3), 3),
                new ReferenceSide(At(4, 3), At(3, 4), 0, new ReferenceArc(At(3, 3), ArcRadius, At(4, 3), Math.PI / 2.0, ArcPlane.Section)),
                new ReferenceSide(At(3, 4), At(0, 4), 3),
                new ReferenceSide(At(0, 4), At(0, 0), 4)
            })
        };

        private static DrawnStroke Line(double from, double to) => new DrawnStroke(StrokeRole.LongLine, false, new[] { At(from, 0), At(to, 0) });

        private static DrawnStroke Contour(int steps = 20) => new DrawnStroke(StrokeRole.Contour, true,
            new[] { At(0, 0), At(4, 0) }
                .Concat(Enumerable.Range(0, steps + 1).Select(step => Math.PI / 2.0 * step / steps).Select(angle => At(3 + Math.Cos(angle), 3 + Math.Sin(angle))))
                .Append(At(0, 4)));

        private static DrawingPoint At(double h, double v) => new DrawingPoint(h, v);

        private static RoleComparison Compare(IReadOnlyList<ReferenceStroke> table, params DrawnStroke[] engine) =>
            Assert.Single(ComparisonRule.Compare(DrawingView.Section, table, engine).Roles);

        private static void AssertMatches(IReadOnlyList<ReferenceStroke> table, params DrawnStroke[] engine)
        {
            var role = Compare(table, engine);
            Assert.True(role.Matches, string.Join("; ", role.Breaches));
        }

        /// <summary>It breaks exactly these conditions, and no other.</summary>
        private static RoleComparison AssertBreaks(
            IReadOnlyList<ReferenceStroke> table, DrawnStroke[] engine, params RuleCondition[] conditions)
        {
            var role = Compare(table, engine);

            Assert.False(role.Matches);
            Assert.Equal(conditions, role.Breaches.Select(breach => breach.Condition).Distinct().OrderBy(condition => condition));
            return role;
        }
    }
}
