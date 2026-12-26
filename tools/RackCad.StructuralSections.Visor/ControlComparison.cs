using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// The control: a tube with a thinner wall against the table of case 4. It HAS to give differences, and exactly the ones foreseen;
    /// if it does not, the comparison cannot be trusted (§6 of the design).
    ///
    /// <para>It is one single pair, fixed by its two fingerprints. That is the only case in which a piece is compared with a table that
    /// is not its own.</para>
    /// </summary>
    public sealed class ControlComparison
    {
        public const string Label = "Control: tiene que dar diferencias";

        /// <summary>The table the control borrows.</summary>
        public const int TableCase = 4;

        /// <summary>Design of I-93, §6.</summary>
        public const string PieceFingerprint = "68edf507d8962327843612f16c0a8aad2982339052006f318a8b5795f04e05c7";

        /// <summary>Amendment A-1 of I-93: the table of case 4.</summary>
        public const string TableFingerprint = "22969e5dc29e9c16b1a85567ec4e2093e9e982811bec6627b47efd2d03556764";

        private const double Tolerance = 0.0001;

        private static readonly (DrawingView View, StrokeRole Role, double Difference)[] Foreseen =
        {
            (DrawingView.Section, StrokeRole.Hole, 0.0350),
            (DrawingView.LongitudinalX, StrokeRole.LongLineHole, 0.0350),
            (DrawingView.LongitudinalY, StrokeRole.LongLineHole, 0.0350),
            (DrawingView.Isometric, StrokeRole.LongLineHole, 0.0286),
            (DrawingView.Isometric, StrokeRole.EndProfileHole, 0.0349)
        };

        private ControlComparison(DrawnPiece piece, ReferenceTable table, IReadOnlyList<ViewComparison> views)
        {
            Piece = piece;
            Table = table;
            Views = views;
            Problems = views.SelectMany(view => view.Roles.SelectMany(role => ProblemsOf(view.View, role))).ToArray();
        }

        public DrawnPiece Piece { get; }

        /// <summary>The table the control borrows: it is not the one of its piece.</summary>
        public ReferenceTable Table { get; }

        public IReadOnlyList<ViewComparison> Views { get; }

        /// <summary>What is not as foreseen. Empty when the control does its job.</summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>The control gave the differences it had to give. It does NOT mean that anything matches.</summary>
        public bool BehavesAsForeseen => Problems.Count == 0;

        public static ControlComparison Run(DrawnPiece piece, ReferenceTable table)
        {
            if (!string.Equals(piece.Fingerprint, PieceFingerprint, StringComparison.Ordinal) ||
                !string.Equals(table.FileFingerprint, TableFingerprint, StringComparison.Ordinal))
            {
                throw new VisorException(
                    "El control solo admite su pareja: la pieza " + PieceFingerprint + " con la tabla " + TableFingerprint +
                    ". Recibió la pieza " + piece.Fingerprint + " y la tabla " + table.FileFingerprint + ".");
            }

            return new ControlComparison(piece, table, ReferenceComparison.Views(piece, table));
        }

        /// <summary>This control with other results, so that the tests can see what is said when it does not do its job.</summary>
        internal ControlComparison With(IReadOnlyList<ViewComparison> views) => new ControlComparison(Piece, Table, views);

        private static IEnumerable<string> ProblemsOf(DrawingView view, RoleComparison role)
        {
            var where = "Control, " + VisorNames.Of(view) + ", " + VisorNames.Of(role.Role) + ": ";
            var foreseen = Foreseen.Where(one => one.View == view && one.Role == role.Role).ToArray();

            if (foreseen.Length == 0)
            {
                return role.Breaches.Select(breach => where + breach);
            }

            var problems = new List<string>();

            if (role.Matches)
            {
                problems.Add(where + "tenía que dar una diferencia y coincide");
            }

            if (!role.Difference.HasValue || Math.Abs(role.Difference.Value - foreseen[0].Difference) > Tolerance)
            {
                problems.Add(where + "se esperaba una diferencia de " + Inches(foreseen[0].Difference) + " y da " +
                    (role.Difference.HasValue ? Inches(role.Difference.Value) : "un papel ausente"));
            }

            if (role.EngineCount != role.TableCount)
            {
                problems.Add(where + "el número de trazos no tenía que cambiar");
            }

            return problems;
        }

        private static string Inches(double value) => VisorNumbers.Inches(value) + " in";
    }
}
