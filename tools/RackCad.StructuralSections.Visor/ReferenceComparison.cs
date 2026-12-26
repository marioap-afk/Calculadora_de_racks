using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>One case in its own posture, against its own table: four comparisons.</summary>
    public sealed class CaseComparison
    {
        internal CaseComparison(DrawnPiece piece, ReferenceTable table, IReadOnlyList<ViewComparison> views)
        {
            Piece = piece;
            Table = table;
            Views = views;
        }

        public DrawnPiece Piece { get; }

        public ReferenceTable Table { get; }

        public IReadOnlyList<ViewComparison> Views { get; }
    }

    /// <summary>
    /// The six cases against their tables, and the control apart. Only the 24 drawings of the cases count as compared or as matching:
    /// the control has a type of its own, without a verdict that could be added to them (INV-08).
    /// </summary>
    public sealed class ReferenceComparison
    {
        private ReferenceComparison(IReadOnlyList<CaseComparison> cases, ControlComparison control)
        {
            Cases = cases;
            Control = control;
        }

        public IReadOnlyList<CaseComparison> Cases { get; }

        public ControlComparison Control { get; }

        public int Compared => Cases.Sum(one => one.Views.Count);

        public int Matching => Cases.Sum(one => one.Views.Count(view => view.Matches));

        /// <summary>Reads the six tables, draws the pieces and compares them. Without all six tables there is no result.</summary>
        public static ReferenceComparison Run(string tableDirectory) => Run(tableDirectory, Pieces.Cases, Pieces.Control);

        /// <summary>The same with other pieces. One that is not the one its table declares is rejected all the same.</summary>
        public static ReferenceComparison Run(string tableDirectory, IReadOnlyList<PieceSpec> cases, PieceSpec control)
        {
            var tables = ReferenceTableReader.ReadAll(tableDirectory);

            if (cases == null || cases.Count != tables.Count)
            {
                throw new VisorException("Hace falta una pieza por cada tabla.");
            }

            return new ReferenceComparison(
                cases.Zip(tables, (piece, table) => Compare(RackCadAdapter.Draw(piece), table)).ToArray(),
                ControlComparison.Run(RackCadAdapter.Draw(control), tables[ControlComparison.TableCase - 1]));
        }

        /// <summary>Compares a piece with a table. A piece that is not the one the table declares is ALWAYS rejected here.</summary>
        public static CaseComparison Compare(DrawnPiece piece, ReferenceTable table)
        {
            if (!string.Equals(piece.Fingerprint, table.PieceFingerprint, StringComparison.Ordinal))
            {
                throw new VisorException(
                    "La pieza " + piece.Key + " no es la de la tabla del caso " + table.CaseNumber + ": la pieza tiene la huella " +
                    piece.Fingerprint + " y la tabla declara " + table.PieceFingerprint + ".");
            }

            return new CaseComparison(piece, table, Views(piece, table));
        }

        /// <summary>The bare rule on the four views. It checks no fingerprint, so only this project may call it.</summary>
        internal static IReadOnlyList<ViewComparison> Views(DrawnPiece piece, ReferenceTable table) =>
            VisorNames.AllViews.Select(view => ComparisonRule.Compare(view, table.In(view), piece.Drawing(view))).ToArray();
    }
}
