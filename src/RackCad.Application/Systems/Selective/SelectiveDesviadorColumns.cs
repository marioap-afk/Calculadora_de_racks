using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The columns of the grid of the desviador of a Selectivo and the post of each one (I-74 Lote 18). The grid counts its columns along the
    /// rack, with the intermediate posts of the medios frentes among them (<see cref="SelectiveDesviadorPlan"/>), so the post P3 is the column 3
    /// only while no front before it is split. A variable governs the level of a POST, so its link asks here for the column.
    /// </summary>
    public sealed class SelectiveDesviadorColumns
    {
        private const double SamePost = 1e-3;

        // The post of each column, in their order: the frame post (Ordinal 0), or the intermediate number Ordinal of the front after Post.
        private readonly IReadOnlyList<(int Post, int Ordinal)> _columns;
        private readonly IReadOnlyList<int> _levels;

        private SelectiveDesviadorColumns(IReadOnlyList<(int Post, int Ordinal)> columns, IReadOnlyList<int> levels)
        {
            _columns = columns;
            _levels = levels;
        }

        /// <summary>The columns of a resolved rack, with the levels its desviador has at each one (the ones of both faces when it has none).</summary>
        public static SelectiveDesviadorColumns Of(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null || catalog == null || system.Bays.Count == 0)
            {
                return new SelectiveDesviadorColumns(Array.Empty<(int, int)>(), Array.Empty<int>());
            }

            var selection = SelectiveSafetyFamilies.SelectedOfType(system.SafetySelections, catalog.SafetyElements, SelectiveSafetyDefaults.DesviadorType)
                            ?? new SelectiveSafetySelection { Side = SafetySide.Both };
            var plan = SelectiveDesviadorPlan.Build(system, catalog, selection);
            var posts = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var columns = new List<(int Post, int Ordinal)>();
            foreach (var x in plan.ColumnXs)
            {
                var post = posts.Count(at => at <= x + SamePost) - 1;
                var own = post >= 0 && Math.Abs(posts[post] - x) <= SamePost;
                columns.Add((post, own ? 0 : columns.Count(column => column.Post == post && column.Ordinal > 0) + 1));
            }

            return new SelectiveDesviadorColumns(columns, plan.LevelCounts);
        }

        /// <summary>The column of the frame post <paramref name="post"/>; null when the grid has none for it.</summary>
        public int? KeyOf(int post)
        {
            for (var key = 0; key < _columns.Count; key++)
            {
                if (_columns[key] == (post, 0)) return key;
            }

            return null;
        }

        /// <summary>The levels of the desviador at the frame post <paramref name="post"/>, as the table of the window shows them.</summary>
        public int LevelsAt(int post) => KeyOf(post) is int key && key < _levels.Count ? _levels[key] : 0;

        /// <summary>Whether a post both racks have is in another column of <paramref name="other"/>.</summary>
        public bool Shifts(SelectiveDesviadorColumns other)
            => other != null && Enumerable.Range(0, Math.Min(_columns.Count, other._columns.Count)).Any(key => _columns[key] != other._columns[key]);

        /// <summary>
        /// The levels a desviador has off, taken from the columns of this rack to those of <paramref name="after"/>, so each post keeps its own
        /// when a medio frente appears, changes or leaves before it. The marks of a column that left go when another post takes its place.
        /// </summary>
        public void Move(SelectiveSafetySelection desviador, SelectiveDesviadorColumns after)
        {
            if (desviador == null || !Shifts(after)) return;
            var moved = new List<SelectiveGridCell>();
            foreach (var cell in desviador.DesviadorOffCells.Where(cell => cell != null))
            {
                var key = cell.Frente;
                if (key >= 0 && key < _columns.Count)
                {
                    var to = after.IndexOf(_columns[key]);
                    if (to < 0 && key < after._columns.Count) continue; // its post left and its column is of another one now
                    if (to >= 0) key = to;
                }

                moved.Add(new SelectiveGridCell { Frente = key, Level = cell.Level });
            }

            desviador.DesviadorOffCells.Clear();
            foreach (var cell in moved) desviador.DesviadorOffCells.Add(cell);
        }

        private int IndexOf((int Post, int Ordinal) column)
        {
            for (var key = 0; key < _columns.Count; key++)
            {
                if (_columns[key] == column) return key;
            }

            return -1;
        }

        /// <summary>
        /// The column of the post <paramref name="post"/> in a design, which is resolved to count what stands before it (less than a millisecond);
        /// null when the grid has no column for it. A design that cannot be resolved draws nothing, and its reason is said where it is
        /// resolved: here its post is its column.
        /// </summary>
        internal static int? KeyOf(SelectivePalletDesign design, RackCatalog products, int post)
            => design == null ? post : KeyIn(() => SelectivePalletDesignDocument.From(design, null, null).ToDomain(), products, post);

        /// <summary>The same in a document.</summary>
        internal static int? KeyOf(SelectivePalletDesignDocument document, RackCatalog products, int post)
            => document == null ? post : KeyIn(document.ToDomain, products, post);

        /// <summary>The columns of a design; null when it cannot be resolved.</summary>
        internal static SelectiveDesviadorColumns Of(SelectivePalletDesign design, RackCatalog products)
            => design == null ? null : In(() => SelectivePalletDesignDocument.From(design, null, null).ToDomain(), products);

        private static int? KeyIn(Func<SelectivePalletDesign> copy, RackCatalog products, int post)
            => In(copy, products) is { } columns ? columns.KeyOf(post) : post;

        // Over a copy: the resolver hands the custom cabeceras of the design to the system as they are.
        private static SelectiveDesviadorColumns In(Func<SelectivePalletDesign> copy, RackCatalog products)
        {
            if (products == null) return null;
            try
            {
                return Of(new SelectiveGeometryResolver().Resolve(copy(), products), products);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
