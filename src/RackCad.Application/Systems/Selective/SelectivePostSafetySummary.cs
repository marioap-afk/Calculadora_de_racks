using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// What the drawing places at one post of a Selectivo, counted as the BOM counts it (<see cref="SelectivePostSafetySummary"/>). A
    /// post is a frame post of the master run (P1 is 0) or an intermediate post that a medio frente plants inside a front: the
    /// desviador reaches those (<see cref="SelectiveDesviadorPlan"/> treats them as real columns) and, since I-72 A-12, the bota
    /// (<see cref="SelectiveIntermediateBoots"/>), so they get their own row and every column still adds up to the BOM.
    /// </summary>
    public sealed class SelectivePostSafetyRow
    {
        internal SelectivePostSafetyRow(int postIndex, int? intermediateOfFront, int intermediateOrdinal, bool isEndPost)
        {
            PostIndex = postIndex;
            IntermediateOfFront = intermediateOfFront;
            IntermediateOrdinal = intermediateOrdinal;
            IsEndPost = isEndPost;
        }

        /// <summary>The frame post (zero-based); for an intermediate post, the frame post on its left.</summary>
        public int PostIndex { get; }

        /// <summary>The front (zero-based) whose medio frente plants this intermediate post; null for a frame post.</summary>
        public int? IntermediateOfFront { get; }

        /// <summary>The order (from 1) of this intermediate post inside its front; 0 for a frame post.</summary>
        public int IntermediateOrdinal { get; }

        public bool IsIntermediate => IntermediateOfFront.HasValue;

        /// <summary>The first or the last frame post of the master run.</summary>
        public bool IsEndPost { get; }

        /// <summary>Where the line of this post stands along the run (the X of the master grid).</summary>
        public double RunX { get; internal set; }

        /// <summary>
        /// I-72 A-12 — the intermediate posts that stand on this line, one for each fondo that plants one there with its cabecera
        /// placed (<see cref="SelectiveCabeceraPresence.Intermediate"/>). Empty for a frame post. They are what an edit of the bota of
        /// this row writes (<see cref="SelectiveBotaConfig.IntermediatePosts"/>).
        /// </summary>
        public IReadOnlyList<SelectiveIntermediatePost> IntermediatePosts { get; internal set; } = Array.Empty<SelectiveIntermediatePost>();

        /// <summary>Botas the planta places at this post (the BOM counts the botas from the planta).</summary>
        public int Boots { get; internal set; }

        /// <summary>A bota protects the near face (the front of fondo 1: «Izquierda»). False when the post has no bota.</summary>
        public bool BootNear { get; internal set; }

        /// <summary>A bota protects the far face (the back of the last fondo: «Derecha»). False when the post has no bota.</summary>
        public bool BootFar { get; internal set; }

        /// <summary>Protectores laterales the planta places at this post.</summary>
        public int SideGuards { get; internal set; }

        /// <summary>The load levels (zero-based: 0 is N1, the first troquel row) of the desviadores at this post, each once.</summary>
        public IReadOnlyList<int> DeflectorLevels { get; internal set; } = Array.Empty<int>();

        /// <summary>Desviadores at this post (both faces count: a level with a desviador on each face is two pieces).</summary>
        public int Deflectors { get; internal set; }

        /// <summary>Separadores entre fondos the lateral corte of this post stacks (the BOM counts them from the cortes).</summary>
        public int Separators { get; internal set; }
    }

    /// <summary>
    /// «Seguridad por poste» of a Selectivo (I-64 A-14, line D, entrega 2; decisions 6 and 13 of the Owner), read from the SAME projections
    /// the BOM counts (<see cref="SelectiveBomBuilder"/>): the planta for the botas and the protectores laterales
    /// (<see cref="SelectiveBomBuilder.CountingPlanta"/>, where a protector lateral replaces the botas of its post), the desviador plan
    /// for the desviadores (<see cref="SelectiveDesviadorPlan"/>, its enabled spots are its physical quantity) and the lateral cortes for
    /// the separadores entre fondos (<see cref="SelectiveBomBuilder.CountingCortes"/>). So every column adds up to its line of the BOM and
    /// the table says nothing the drawing does not place. A planta piece belongs to the post whose line is the nearest to where it is
    /// inserted, as in <c>DynamicPostSafetySummary</c>.
    /// <para>
    /// The face of a bota is read from the one resolution of faces the planta itself consumes
    /// (<see cref="SelectiveSafetySelection.BootFacesAt"/>, through <see cref="SelectiveSafetyEnds.BootCopiesForPost"/>), and only where the
    /// planta does place botas. Near is the low end of the rack's OWN depth axis (the front post of fondo 1), far the high end: never a
    /// world coordinate, so mirroring the drawing in AutoCAD does not change which face is which. A face is said only when the cabecera
    /// of that end of the line is placed (<see cref="SelectiveCabeceraPresence.LineEnds"/>): where it is not, its bota is not there.
    /// </para>
    /// <para>
    /// I-72 A-12: every intermediate post of a medio frente whose cabecera is placed has its row, with or without desviadores, and
    /// the botas the planta places on its line are counted there and not at the nearest frame post. A row is a LINE: the posts that
    /// two fondos plant at the same place are one row, as the posts of a frame line are.
    /// </para>
    /// </summary>
    public static class SelectivePostSafetySummary
    {
        private const double SamePost = 1e-3;

        public static IReadOnlyList<SelectivePostSafetyRow> Build(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null || catalog == null || system.Bays.Count == 0)
            {
                return Array.Empty<SelectivePostSafetyRow>();
            }

            var grid = SelectiveDepthLayout.MasterGrid(system, catalog);
            var postXs = grid.PostXs;
            if (postXs == null || postXs.Count == 0)
            {
                return Array.Empty<SelectivePostSafetyRow>();
            }

            var frames = Enumerable.Range(0, postXs.Count)
                .Select(post => new SelectivePostSafetyRow(post, null, 0, post == 0 || post == postXs.Count - 1) { RunX = postXs[post] })
                .ToList();

            // I-72 A-12: the lines of intermediate posts, from the cabeceras that are placed (the one authority of the drawing).
            var lines = new List<Line>();
            var presence = SelectiveCabeceraPresence.Of(system, catalog, grid.TroquelXs);
            var fondos = SelectiveDepthLayout.Count(system);
            for (var k = 0; k < fondos; k++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                for (var front = 0; bays != null && front < bays.Count && front < postXs.Count; front++)
                {
                    var tramos = presence.Tramos(k, front);
                    for (var t = 1; tramos != null && t < tramos.Count; t++)
                    {
                        if (presence.Intermediate(k, front, t))
                        {
                            LineAt(lines, front, postXs[front] + tramos[t].StartOffset).Posts.Add(new SelectiveIntermediatePost(k, front, t));
                        }
                    }
                }
            }

            // Botas and protectores laterales: the planta the BOM counts. The post lines run along Y there. A bota belongs to the
            // nearest line, of a frame or of an intermediate post; a protector lateral is of a frame.
            foreach (var instance in SelectiveBomBuilder.CountingPlanta(system, catalog))
            {
                if (IsType(instance, catalog, SelectiveSafetyDefaults.BotaType))
                {
                    var frame = Nearest(postXs, instance.Insertion.Y);
                    var line = lines.OrderBy(l => Math.Abs(l.X - instance.Insertion.Y)).FirstOrDefault();
                    if (line != null && Math.Abs(line.X - instance.Insertion.Y) < Math.Abs(postXs[frame] - instance.Insertion.Y)) line.Boots++;
                    else frames[frame].Boots++;
                }
                else if (IsType(instance, catalog, SelectiveSafetyDefaults.LateralType))
                {
                    frames[Nearest(postXs, instance.Insertion.Y)].SideGuards++;
                }
            }

            var bota = SelectiveSafetyFamilies.SelectedOfType(system.SafetySelections, catalog.SafetyElements, SelectiveSafetyDefaults.BotaType);
            foreach (var row in frames.Where(r => r.Boots > 0 && bota != null))
            {
                // I-72 (R-7, decisions §32): what was asked for the post, on the ends of its line whose cabecera is placed. The bota of
                // the other end is not there (A12-INV-04): the planta, the corte and the frontal ask the same two ends.
                var faces = bota.BootFacesAt(row.PostIndex);
                var ends = presence.LineEnds(row.PostIndex);
                row.BootNear = faces.Near && ends.Low;
                row.BootFar = faces.Far && ends.High;
            }

            // Separadores entre fondos: the lateral cortes the BOM counts, one corte per frame post.
            foreach (var corte in SelectiveBomBuilder.CountingCortes(system, catalog))
            {
                if (corte.PostIndex < 0 || corte.PostIndex >= frames.Count)
                {
                    continue;
                }

                frames[corte.PostIndex].Separators += corte.Largueros.Count(instance => instance.Role == HeaderBlockRole.Separator);
            }

            // Desviadores: the enabled spots of the plan, which is what the BOM counts. A spot on a frame post goes to its row; a spot on
            // an intermediate post of a medio frente goes to the row of that post.
            var spots = SelectiveDesviadorPlan.Build(system, catalog).Spots.Where(spot => spot.Enabled).ToList();
            var byFrame = new Dictionary<int, List<SelectiveDesviadorPlan.Spot>>();
            foreach (var spot in spots)
            {
                var frame = FramePostAt(postXs, spot.RunPostX);
                if (frame.HasValue)
                {
                    Add(byFrame, frame.Value, spot);
                }
                else
                {
                    LineAt(lines, FrontAt(postXs, spot.RunPostX), spot.RunPostX).Spots.Add(spot);
                }
            }

            foreach (var pair in byFrame)
            {
                SetDeflectors(frames[pair.Key], pair.Value);
            }

            var rows = new List<SelectivePostSafetyRow>(frames.Count + lines.Count);
            for (var post = 0; post < frames.Count; post++)
            {
                rows.Add(frames[post]);
                var ordinal = 0;
                foreach (var line in lines.Where(l => l.Front == post).OrderBy(l => l.X))
                {
                    var row = new SelectivePostSafetyRow(post, post, ++ordinal, false)
                    {
                        RunX = line.X, IntermediatePosts = line.Posts.ToList(), Boots = line.Boots,
                    };
                    if (line.Boots > 0 && bota != null)
                    {
                        var faces = line.Posts.Select(p => SelectiveIntermediateBoots.Faces(system, bota, p.Fondo, p.Front, p.Boundary)).ToList();
                        row.BootNear = faces.Any(f => f.Near);
                        row.BootFar = faces.Any(f => f.Far);
                    }

                    SetDeflectors(row, line.Spots);
                    rows.Add(row);
                }
            }

            return rows;
        }

        // One line of intermediate posts of a front: the posts the fondos plant at the same place along the run.
        private sealed class Line
        {
            public int Front;
            public double X;
            public int Boots;
            public List<SelectiveIntermediatePost> Posts { get; } = new List<SelectiveIntermediatePost>();
            public List<SelectiveDesviadorPlan.Spot> Spots { get; } = new List<SelectiveDesviadorPlan.Spot>();
        }

        private static Line LineAt(List<Line> lines, int front, double x)
        {
            var line = lines.FirstOrDefault(l => l.Front == front && Math.Abs(l.X - x) <= SamePost);
            if (line == null)
            {
                line = new Line { Front = front, X = x };
                lines.Add(line);
            }

            return line;
        }

        private static void SetDeflectors(SelectivePostSafetyRow row, IReadOnlyCollection<SelectiveDesviadorPlan.Spot> spots)
        {
            row.Deflectors = spots.Count;
            row.DeflectorLevels = spots.Select(spot => spot.Level).Distinct().OrderBy(level => level).ToList();
        }

        private static void Add<TKey>(IDictionary<TKey, List<SelectiveDesviadorPlan.Spot>> target, TKey key, SelectiveDesviadorPlan.Spot spot)
        {
            if (!target.TryGetValue(key, out var list))
            {
                list = new List<SelectiveDesviadorPlan.Spot>();
                target[key] = list;
            }

            list.Add(spot);
        }

        // The frame post at that run X, or null when the X is an intermediate post of a medio frente.
        private static int? FramePostAt(IReadOnlyList<double> postXs, double x)
        {
            var nearest = Nearest(postXs, x);
            return Math.Abs(postXs[nearest] - x) <= SamePost ? nearest : (int?)null;
        }

        // The front an intermediate post stands in: the last frame post on its left.
        private static int FrontAt(IReadOnlyList<double> postXs, double x)
        {
            var front = 0;
            for (var i = 0; i < postXs.Count - 1; i++)
            {
                if (postXs[i] < x) front = i;
            }

            return front;
        }

        private static int Nearest(IReadOnlyList<double> positions, double at)
        {
            var best = 0;
            for (var i = 1; i < positions.Count; i++)
            {
                if (Math.Abs(positions[i] - at) < Math.Abs(positions[best] - at)) best = i;
            }

            return best;
        }

        private static bool IsType(HeaderBlockInstance instance, RackCatalog catalog, string type)
        {
            if (instance == null || instance.Role != HeaderBlockRole.Safety || string.IsNullOrWhiteSpace(instance.PieceId))
            {
                return false;
            }

            var element = catalog.SafetyElements?.FirstOrDefault(entry => string.Equals(entry?.Id, instance.PieceId, StringComparison.OrdinalIgnoreCase));
            return element != null && SelectiveSafetyDefaults.IsType(element.Type, type);
        }
    }
}
