using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Resolves the physical DESVIADOR pieces once for drawing, BOM and UI. One logical grid cell is a resolved
    /// post × load-level; <see cref="SelectiveSafetySelection.Side"/> selects the frontmost aisle face (Left), the
    /// mirrored backmost aisle face (Right), or both. The first load row always sits above the post's first
    /// TROQUEL_LARGUERO, even when the pallet rests on the floor without a beam; every upper row sits 6" below its
    /// beam. Intermediate medio-frente posts are real columns in this grid.
    /// <para>
    /// I-72 (decisions §36; the Owner: «mismo troquel»): that troquel is the one of the larguero — in a rack of structural
    /// cabeceras, the hook of the channel of each frame post, not the one of the formed post such a rack keeps to go back to.
    /// X and Y are read from <see cref="SelectivePostGeometry.Compute"/>, where the frontal reads the hook of its largueros. An
    /// intermediate post takes the hook of the LEFT post of its front: the larguero of its tramo hangs from that one, whatever
    /// post is planted there.
    /// </para>
    /// <para>
    /// I-72 A-12: a desviador is bolted to a post, so a post whose cabecera is not placed
    /// (<see cref="SelectiveCabeceraPresence"/>) carries none. Its COLUMN keeps its place in the grid — the cells of the other
    /// posts, and what a drawing of before switched off in them, stay on the same posts — and the face does not move to
    /// another fondo.
    /// </para>
    /// </summary>
    public static class SelectiveDesviadorPlan
    {
        public const double BeamYOffset = 6.0;

        /// <summary>The noise of subtracting two Y: a clear, or what it lacks, that differs by less is the same.</summary>
        private const double ClearTolerance = 1e-6;

        /// <summary>
        /// PB-002 (I-32) — THE rule that turns a post index into the off-cell key of a desviador grid, so the lateral,
        /// the two frontal cuts, the planta and the BOM cannot disagree about which cell the user switched off.
        ///
        /// With <see cref="SelectiveSafetySelection.DesviadorCellsAreByPost"/> the key IS the post index: the grid has
        /// one column per post and that is what Push Back stores. Otherwise it collapses onto the last front, which is
        /// the historical dynamic reading and stays byte-identical.
        /// <para>
        /// I-64, cuarta tanda (decision of the Owner, 2026-11-26): a Dinámico whose desviador carries
        /// <see cref="SelectiveDesviadorConfig.CellsByPost"/> (a new rack, or one whose desviador was edited in the RackCad window) is read
        /// by post too, with this same rule; a document without it keeps the historic reading.
        /// </para>
        /// </summary>
        public static int CellKey(SelectiveSafetySelection selection, int postIndex, int frontCount)
            => selection?.DesviadorCellsAreByPost == true || selection?.Desviador.CellsByPost == true
                ? postIndex
                : Math.Min(postIndex, Math.Max(0, frontCount - 1));

        public enum AisleFace
        {
            Front,
            Back
        }

        public sealed class Spot
        {
            public int PostIndex { get; internal set; }
            public int Level { get; internal set; }
            public double RunPostX { get; internal set; }
            public double DepthPostX { get; internal set; }
            public double Y { get; internal set; }

            /// <summary>The X of the larguero troquel of its post, from the origin of the post: where the frontal draws it.</summary>
            public double TroquelX { get; internal set; }
            public AisleFace Face { get; internal set; }
            public bool Mirrored => Face == AisleFace.Back;
            public bool Enabled { get; internal set; }
        }

        public sealed class ClearanceIssue
        {
            public int PostIndex { get; internal set; }
            public int LowerLevel { get; internal set; }
            public int UpperLevel { get; internal set; }
            public double Clear { get; internal set; }
        }

        public sealed class Result
        {
            private const double SameLine = 1e-3;

            private readonly HashSet<(int Frente, int Level)> offCells; // the cells that are off, in the columns of THIS plan

            internal Result(
                IReadOnlyList<Spot> spots,
                IReadOnlyList<int> levelCounts,
                IReadOnlyList<ClearanceIssue> clearanceIssues,
                double longitud,
                double firstLevelHeight,
                HashSet<(int Frente, int Level)> offCells = null,
                IReadOnlyList<double> columnXs = null)
            {
                Spots = spots;
                ColumnXs = columnXs ?? Array.Empty<double>();
                LevelCounts = levelCounts;
                ClearanceIssues = clearanceIssues;
                NarrowestClearance = clearanceIssues.OrderBy(issue => issue.Clear).FirstOrDefault();
                Longitud = longitud;
                FirstLevelHeight = firstLevelHeight;
                this.offCells = offCells;
            }

            public IReadOnlyList<Spot> Spots { get; }
            public IReadOnlyList<int> LevelCounts { get; }

            /// <summary>Where each column of the grid is along the rack, also one whose cabecera is not placed (I-74 Lote 18).</summary>
            public IReadOnlyList<double> ColumnXs { get; }

            public IReadOnlyList<ClearanceIssue> ClearanceIssues { get; }

            /// <summary>The one issue a rack is told about: the one with the smallest clear; null without any (I-74 Lote 03, Proposal V3 §8.1).</summary>
            public ClearanceIssue NarrowestClearance { get; }

            public double Longitud { get; }
            public double FirstLevelHeight { get; }
            public int PhysicalQuantity => Spots.Count(s => s.Enabled);

            /// <summary>
            /// I-72 (R-2, decisions §32) — what the view of ONE fondo asks the plan of the WHOLE rack before it draws a desviador on
            /// one of its own posts: whether the line of posts at <paramref name="runPostX"/> carries desviadores —a cabecera of
            /// that line is placed on a face that has them— and the cell of <paramref name="level"/> of that line is on. The cell is
            /// read in the columns of THIS plan, the ones the grid of the window switches off; a fondo may not have all of them.
            /// </summary>
            public bool PlacesAt(double runPostX, int level)
            {
                var onTheLine = Spots.FirstOrDefault(spot => Math.Abs(spot.RunPostX - runPostX) <= SameLine);
                return onTheLine != null && (offCells == null || !offCells.Contains((onTheLine.PostIndex, level)));
            }
        }

        /// <summary>Only even integral inches strictly above 8 are accepted by both configurable dimensions.</summary>
        public static bool IsValidEvenAbove8(double value)
        {
            if (value <= 8.0 || Math.Abs(value - Math.Round(value)) > 1e-6)
            {
                return false;
            }

            return ((long)Math.Round(value)) % 2L == 0L;
        }

        /// <summary>The note of <paramref name="issue"/> for desviadores of <paramref name="longitud"/>; <paramref name="post"/> is the name of its post.</summary>
        public static string ClearanceText(ClearanceIssue issue, double longitud, string post)
        {
            string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
            var recommended = Math.Floor(issue.Clear / 2.0) * 2.0;
            return "Nota: el claro mínimo entre niveles con desviador es de " + Num(issue.Clear) + " in en " + post + ", menor que la longitud de "
                   + Num(longitud) + " in. "
                   + (recommended > 8.0 ? "Prueba " + Num(recommended) + " in o menos, o quita ese nivel en la tabla." : "Quita ese nivel en la tabla.");
        }

        /// <summary>The name of the post of <paramref name="issue"/> for who has no better one: «P2».</summary>
        public static string PostName(ClearanceIssue issue) => "P" + (issue.PostIndex + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>Whether the narrowest clear of <paramref name="after"/> lacks more to its longitud than the one of <paramref name="before"/>.</summary>
        internal static bool LacksMore(Result before, Result after)
            => after.Longitud - after.NarrowestClearance.Clear > before.Longitud - before.NarrowestClearance.Clear + ClearTolerance;

        public static Result Build(SelectiveRackSystem system, RackCatalog catalog)
        {
            var selection = SelectiveSafetyFamilies.SelectedOfType(
                system?.SafetySelections,
                catalog?.SafetyElements,
                SelectiveSafetyDefaults.DesviadorType);
            return Build(system, catalog, selection);
        }

        /// <summary>Build with an explicit working selection so the editor can preview dimensions before committing.</summary>
        public static Result Build(SelectiveRackSystem system, RackCatalog catalog, SelectiveSafetySelection selection)
        {
            var longitud = Effective(selection?.DesviadorLongitud, SelectiveSafetyDefaults.DesviadorLongitud);
            var firstHeight = Effective(selection?.DesviadorPrimerNivelAltura, SelectiveSafetyDefaults.DesviadorPrimerNivelAltura);
            if (system == null || catalog == null || selection == null || system.Bays.Count == 0)
            {
                return new Result(Array.Empty<Spot>(), Array.Empty<int>(), Array.Empty<ClearanceIssue>(), longitud, firstHeight);
            }

            var raw = new List<RawPost>();
            var offsets = SelectiveDepthLayout.Offsets(system);
            for (var fondo = 0; fondo < offsets.Count; fondo++)
            {
                if (selection.Side == SafetySide.Left || selection.Side == SafetySide.Both)
                {
                    AddFace(raw, system, catalog, fondo, AisleFace.Front, offsets[fondo], firstHeight);
                }

                if (selection.Side == SafetySide.Right || selection.Side == SafetySide.Both)
                {
                    AddFace(raw, system, catalog, fondo, AisleFace.Back,
                        offsets[fondo] + SelectiveDepthLayout.CabeceraDepthOfFondo(system, fondo), firstHeight);
                }
            }

            // In a corner layout a deeper fondo can stop before the master run. At every run post, retain the
            // frontmost/backmost face that actually REACHES that X instead of assuming fondo 0/last reach everywhere.
            raw = raw.GroupBy(p => (p.Face, X: Round(p.RunPostX)))
                .Select(g => g.Key.Face == AisleFace.Front
                    ? g.OrderBy(p => p.DepthPostX).First()
                    : g.OrderByDescending(p => p.DepthPostX).First())
                .ToList();

            var postXs = raw.Select(p => Round(p.RunPostX)).Distinct().OrderBy(x => x).ToList();
            var postIndex = new Dictionary<double, int>();
            for (var i = 0; i < postXs.Count; i++) postIndex[postXs[i]] = i;

            var off = SelectiveSafetyGrid.OffCellKeys(selection.DesviadorOffCells);
            var spots = new List<Spot>();
            var levelCounts = new int[postXs.Count];
            foreach (var post in raw.OrderBy(p => p.RunPostX).ThenBy(p => p.Face))
            {
                var index = postIndex[Round(post.RunPostX)];
                var ys = new List<double> { post.FirstY };
                ys.AddRange(post.UpperYs.OrderBy(y => y));
                levelCounts[index] = Math.Max(levelCounts[index], ys.Count);
                if (!post.Placed)
                {
                    continue; // I-72 A-12: no cabecera on that face of the line, so no post to bolt a desviador to
                }

                for (var level = 0; level < ys.Count; level++)
                {
                    spots.Add(new Spot
                    {
                        PostIndex = index,
                        Level = level,
                        RunPostX = post.RunPostX,
                        DepthPostX = post.DepthPostX,
                        Y = ys[level],
                        TroquelX = post.TroquelX,
                        Face = post.Face,
                        Enabled = !off.Contains((index, level))
                    });
                }
            }

            var issues = new List<ClearanceIssue>();
            foreach (var group in spots.Where(s => s.Enabled).GroupBy(s => (s.Face, RunX: Round(s.RunPostX))))
            {
                var ordered = group.OrderBy(s => s.Y).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    var clear = ordered[i].Y - ordered[i - 1].Y;
                    if (clear + ClearTolerance < longitud)
                    {
                        issues.Add(new ClearanceIssue
                        {
                            PostIndex = ordered[i].PostIndex,
                            LowerLevel = ordered[i - 1].Level,
                            UpperLevel = ordered[i].Level,
                            Clear = clear
                        });
                    }
                }
            }

            return new Result(spots, levelCounts, issues, longitud, firstHeight, off, postXs);
        }

        private static void AddFace(
            ICollection<RawPost> target,
            SelectiveRackSystem system,
            RackCatalog catalog,
            int fondo,
            AisleFace face,
            double depthPostX,
            double firstHeight)
        {
            var bays = SelectiveDepthLayout.BaysOfFondo(system, fondo);
            if (bays == null || bays.Count == 0)
            {
                return;
            }

            var fondoView = SelectiveDepthLayout.FondoSystemView(system, fondo);
            var layout = SelectivePostGeometry.Compute(fondoView, catalog);
            var presence = SelectiveCabeceraPresence.OfFace(bays, catalog, layout.TroquelXs); // I-72 A-12: the posts that stand
            var byX = new Dictionary<double, RawPost>();

            for (var i = 0; i < layout.PostXs.Count; i++)
            {
                var post = GetPost(byX, layout.PostXs[i], depthPostX, face, layout.TroquelXs[i], layout.TroquelYs[i] + firstHeight);
                post.Placed = presence.Frame(0, i);
                AddBayRows(post, i > 0 ? bays[i - 1] : null);
                AddBayRows(post, i < bays.Count ? bays[i] : null);
            }

            for (var bayIndex = 0; bayIndex < bays.Count && bayIndex < layout.TroquelXs.Count; bayIndex++)
            {
                var bay = bays[bayIndex];
                var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
                var tramos = SelectiveMedioFrente.Resolve(bay, layout.TroquelXs[bayIndex], inicioX);
                if (tramos == null) continue;

                for (var t = 1; t < tramos.Count; t++)
                {
                    var x = layout.PostXs[bayIndex] + tramos[t].StartOffset;
                    var post = GetPost(byX, x, depthPostX, face, layout.TroquelXs[bayIndex], layout.TroquelYs[bayIndex] + firstHeight);
                    post.Placed = presence.Intermediate(0, bayIndex, t);
                    AddBayRows(post, bay);
                }
            }

            foreach (var post in byX.Values)
            {
                if (post.HasLoad) target.Add(post);
            }
        }

        private static RawPost GetPost(
            IDictionary<double, RawPost> posts,
            double runPostX,
            double depthPostX,
            AisleFace face,
            double troquelX,
            double firstY)
        {
            var key = Round(runPostX);
            if (!posts.TryGetValue(key, out var post))
            {
                post = new RawPost
                {
                    RunPostX = runPostX,
                    DepthPostX = depthPostX,
                    Face = face,
                    TroquelX = troquelX,
                    FirstY = firstY
                };
                posts[key] = post;
            }

            return post;
        }

        private static void AddBayRows(RawPost post, SelectiveBay bay)
        {
            if (bay == null || (bay.FloorPalletCount <= 0 && bay.Levels.Count == 0))
            {
                return;
            }

            post.HasLoad = true;
            // With a floor pallet, every resolved beam is an upper row. With a floor beam, resolved beam 0 is the
            // first load row and is replaced by the configurable first-troquel position; upper beams start at 1.
            var firstUpper = bay.FloorPalletCount > 0 ? 0 : 1;
            for (var i = firstUpper; i < bay.Levels.Count; i++)
            {
                post.UpperYs.Add(Round(bay.Levels[i].Y - BeamYOffset));
            }
        }

        private static double Effective(double? value, double fallback)
            => value.HasValue && IsValidEvenAbove8(value.Value) ? value.Value : fallback;

        private static double Round(double value) => Math.Round(value, 4);

        private sealed class RawPost
        {
            public double RunPostX;
            public double DepthPostX;
            public AisleFace Face;
            public double TroquelX;
            public double FirstY;
            public bool HasLoad;
            public bool Placed = true; // its cabecera is placed (I-72 A-12)
            public HashSet<double> UpperYs { get; } = new HashSet<double>();
        }
    }
}
