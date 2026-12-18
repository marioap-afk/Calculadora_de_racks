using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The parrilla PLAN of a resolved run: for each (frente, nivel) grid cell, the LOAD ROWS that carry decks — a full
    /// bay is one row, a medio frente one row per loaded tramo, and every fondo contributes its own. The geometry here
    /// does not depend on the manual frente/cantidad, so the editor resolves it ONCE and then recounts on each keystroke
    /// through <see cref="SelectiveFrontalBuilder.ParrillaRow"/> — the same rule the frontal draw and the BOM use, so the
    /// number shown in the dialog is the number drawn and the number quoted. Pure: no AutoCAD.
    /// </summary>
    public static class SelectiveParrillaPlan
    {
        /// <summary>One load row that can carry decks: its clear span and the tarima it holds.</summary>
        public readonly struct LoadRow
        {
            public LoadRow(double startOffset, double span, double palletFrente, int palletCount, bool fitToSpan)
            {
                StartOffset = startOffset;
                Span = span;
                PalletFrente = palletFrente;
                PalletCount = palletCount;
                FitToSpan = fitToSpan;
            }

            /// <summary>Offset of this row's left post within the bay (0 for a full bay; a tramo's start for a medio
            /// frente), so a view can place the decks without re-resolving the tramos (I-22, E6).</summary>
            public double StartOffset { get; }

            /// <summary>Clear span (in) the decks are distributed over: the bay's larguero length, or a tramo's.</summary>
            public double Span { get; }

            public double PalletFrente { get; }

            public int PalletCount { get; }

            /// <summary>True for a medio-frente tramo (the count is derived from the span, as the tarimas are).</summary>
            public bool FitToSpan { get; }
        }

        /// <summary>Every load row at one (frente, nivel) grid cell, across all fondos.</summary>
        public sealed class Cell
        {
            public Cell(int frente, int level)
            {
                Frente = frente;
                Level = level;
            }

            public int Frente { get; }

            public int Level { get; }

            public IList<LoadRow> Rows { get; } = new List<LoadRow>();
        }

        /// <summary>
        /// The grid cells of <paramref name="system"/> with their load rows, keyed by (frente, nivel). Resolves the
        /// medio-frente tramos on the MASTER troquel grid, as the BOM does (every fondo's posts are a prefix of it).
        /// </summary>
        public static IReadOnlyList<Cell> Cells(SelectiveRackSystem system, RackCatalog catalog)
        {
            var cells = new List<Cell>();
            if (system == null)
            {
                return cells;
            }

            var byKey = new Dictionary<(int, int), Cell>();
            var troquelXs = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs;

            for (var k = 0; k < SelectiveDepthLayout.Count(system); k++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                if (bays == null)
                {
                    continue;
                }

                for (var i = 0; i < bays.Count; i++)
                {
                    var bay = bays[i];
                    if (bay == null || bay.BeamLength <= 0.0)
                    {
                        continue;
                    }

                    var troquelX = i < troquelXs.Count ? troquelXs[i] : 0.0;
                    var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
                    var tramos = SelectiveMedioFrente.Resolve(bay, troquelX, inicioX);

                    for (var lvl = 0; lvl < bay.Levels.Count; lvl++)
                    {
                        var level = bay.Levels[lvl];
                        if (!level.CarriesLoad)
                        {
                            continue; // I-78: a parrilla rests on two largueros; a level with one side has no load row (nor a cell to warn of)
                        }

                        if (!byKey.TryGetValue((i, lvl), out var cell))
                        {
                            cell = new Cell(i, lvl);
                            byKey[(i, lvl)] = cell;
                            cells.Add(cell);
                        }

                        if (tramos == null)
                        {
                            cell.Rows.Add(new LoadRow(0.0, bay.BeamLength, level.PalletFrente, level.PalletCount, false));
                            continue;
                        }

                        foreach (var tramo in tramos)
                        {
                            if (tramo.Loaded)
                            {
                                cell.Rows.Add(new LoadRow(tramo.StartOffset, tramo.Length, level.PalletFrente, level.PalletCount, true));
                            }
                        }
                    }
                }
            }

            return cells;
        }

        /// <summary>Decks at <paramref name="cell"/> for a manual width/count (0 = automatic): the sum over its load rows.</summary>
        public static int CountIn(Cell cell, double overrideFrente, int overrideCount)
        {
            if (cell == null)
            {
                return 0;
            }

            var total = 0;
            foreach (var row in cell.Rows)
            {
                total += SelectiveFrontalBuilder.ParrillaRow(row.Span, row.PalletFrente, row.PalletCount, overrideFrente, overrideCount, row.FitToSpan).count;
            }

            return total;
        }

        /// <summary>
        /// The largest cantidad forceable at <paramref name="cell"/>: the TIGHTEST fit among the rows that can hold at
        /// least one deck, at the width the manual <paramref name="overrideFrente"/> (or each row's tarima) gives.
        /// A row that holds NO deck is skipped rather than dragging the answer to 0 — a tramo narrower than its tarima
        /// holds no tarima either, so it is inherently empty and lowering the cantidad cannot change that; it must not
        /// veto a cantidad the other rows can take. 0 only when NO row holds a deck, i.e. the cell draws nothing
        /// whatever is typed — ask <see cref="CountIn"/>, not this, for "does this cell draw anything".
        /// </summary>
        public static int MaxCountIn(Cell cell, double overrideFrente)
        {
            if (cell == null)
            {
                return 0;
            }

            var max = 0; // 0 = still unset; every counted row contributes at least 1
            foreach (var row in cell.Rows)
            {
                var frente = overrideFrente > 0.0 ? overrideFrente : row.PalletFrente;
                var fit = SelectiveFrontalBuilder.PalletFit(row.Span, frente);
                if (fit <= 0)
                {
                    continue; // inherently empty row: no tarima fits it either, so no cantidad can fill it
                }

                max = max == 0 ? fit : Math.Min(max, fit);
            }

            return max;
        }

        /// <summary>
        /// Why <paramref name="width"/> (0 = the one of the pallet) cannot be the width of each parrilla of <paramref name="selection"/>, or
        /// null: none fits in any cell that has parrilla, or the count asked for does not fit somewhere. It is the rule of the panel of the
        /// window, here so a link and a change of variables follow the same one (I-74 Lote 04, ADR-0056).
        /// </summary>
        public static string WidthRefusal(IReadOnlyList<Cell> cells, SelectiveSafetySelection selection, double width)
        {
            var on = OnCells(cells, selection);
            return on.Count > 0 && on.All(cell => CountIn(cell, width, selection.ParrillaCantidad) <= 0)
                ? "No cabe ninguna parrilla de " + width.ToString("0.###", CultureInfo.InvariantCulture) + " in en las celdas con parrilla. Bájalo o déjalo vacío."
                : TooMany(on, width, selection.ParrillaCantidad);
        }

        /// <summary>Why <paramref name="count"/> parrillas per level do not fit with that width, with the cells where they do not; null when they do.</summary>
        public static string TooMany(IEnumerable<Cell> cells, double width, int count)
        {
            var offenders = Crowded(cells, width, count);
            if (offenders.Count == 0) return null;
            var names = offenders.Select(o => CellName(o.Cell) + " (caben " + o.Max.ToString(CultureInfo.InvariantCulture) + ")").ToList();
            return "No caben " + count.ToString(CultureInfo.InvariantCulture) + " por nivel en " + string.Join(", ", names.Take(4))
                   + (names.Count > 4 ? " y " + (names.Count - 4).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty)
                   + ". Baja la cantidad o el ancho, o quita esas celdas.";
        }

        /// <summary>How much is missing: the cells with parrilla where none fits, and the parrillas asked for that do not fit in the others.</summary>
        internal static int Lacking(IReadOnlyList<Cell> cells, SelectiveSafetySelection selection)
        {
            var on = OnCells(cells, selection);
            return on.Count(cell => CountIn(cell, selection.ParrillaFrente, selection.ParrillaCantidad) <= 0)
                   + Crowded(on, selection.ParrillaFrente, selection.ParrillaCantidad).Sum(found => selection.ParrillaCantidad - found.Max);
        }

        /// <summary>The cells where some parrilla fits, but not as many as asked for, with how many do.</summary>
        internal static IReadOnlyList<(Cell Cell, int Max)> Crowded(IEnumerable<Cell> cells, double width, int count)
            => count <= 0 ? Array.Empty<(Cell, int)>()
                : cells.Select(cell => (Cell: cell, Max: MaxCountIn(cell, width))).Where(found => found.Max > 0 && count > found.Max).ToList();

        /// <summary>The cells that have parrilla.</summary>
        public static IReadOnlyList<Cell> OnCells(IReadOnlyList<Cell> cells, SelectiveSafetySelection selection)
        {
            var off = SelectiveSafetyGrid.OffCellKeys(selection.ParrillaOffCells);
            return cells.Where(cell => !off.Contains((cell.Frente, cell.Level))).ToList();
        }

        /// <summary>The cells that are on in <paramref name="selection"/> and draw no deck at all (I-74 Lote 03, Proposal V3 §8.1).</summary>
        public static IReadOnlyList<Cell> EmptyCells(IReadOnlyList<Cell> cells, SelectiveSafetySelection selection)
        {
            if (cells == null || selection == null) return Array.Empty<Cell>();
            var off = SelectiveSafetyGrid.OffCellKeys(selection.ParrillaOffCells);
            return cells.Where(cell => !off.Contains((cell.Frente, cell.Level))
                                       && CountIn(cell, selection.ParrillaFrente, selection.ParrillaCantidad) <= 0).ToList();
        }

        /// <summary>The note that names those cells, <paramref name="maximum"/> of them at most; null without any.</summary>
        public static string EmptyText(IReadOnlyList<Cell> cells, int maximum = 4)
            => cells == null || cells.Count == 0
                ? null
                : "No cabe ninguna parrilla en " + string.Join(", ", cells.Take(maximum).Select(CellName))
                  + (cells.Count > maximum ? " y " + (cells.Count - maximum).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty)
                  + ": ahí no se dibuja ninguna.";

        /// <summary>
        /// The name of a cell in a note: «F1 · larguero 2». By its larguero (its grid), not by the level of the matrix: the same larguero is
        /// N1 in a front with «Larguero a piso» and N2 in one without it.
        /// </summary>
        public static string CellName(Cell cell)
            => "F" + (cell.Frente + 1).ToString(CultureInfo.InvariantCulture) + " · larguero " + (cell.Level + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>The (fondo, frente, level) cells that draw AT LEAST ONE deck for the given manual width/count — i.e.
        /// <see cref="CountIn"/> &gt; 0 on that fondo's cell. Resolved per fondo (so the aggregation across fondos does
        /// not hide a per-fondo cell) so the lateral, which draws one deck per REACHING fondo per grid-on level, can
        /// look up existence without re-traversing the tramos (I-22, E6).</summary>
        public static HashSet<(int Fondo, int Frente, int Level)> DeckCells(
            SelectiveRackSystem system, RackCatalog catalog, double overrideFrente, int overrideCount)
        {
            var set = new HashSet<(int, int, int)>();
            if (system == null)
            {
                return set;
            }

            var count = SelectiveDepthLayout.Count(system);
            for (var k = 0; k < count; k++)
            {
                foreach (var cell in Cells(SelectiveDepthLayout.FondoSystemView(system, k), catalog))
                {
                    if (CountIn(cell, overrideFrente, overrideCount) > 0)
                    {
                        set.Add((k, cell.Frente, cell.Level));
                    }
                }
            }

            return set;
        }
    }
}
