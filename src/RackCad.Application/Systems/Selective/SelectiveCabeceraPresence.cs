using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The ONE place that answers "is this cabecera placed?" in a Selectivo (I-72 A-12, A12-INV-04 and A12-INV-07; the Owner:
    /// «si se ponen dos frentes medios seguidos pero contrarios, se coloca una cabecera en medio que no va»).
    /// <para>
    /// A cabecera is placed only where a larguero of ITS fondo reaches it. A front that is not split counts as a front with
    /// largueros, as always — and so does a split that does not fit, which is drawn as a whole front
    /// (<see cref="SelectiveMedioFrente.Resolve"/> returns null for both). In a split front, a tramo marked empty carries no
    /// larguero. So:
    /// </para>
    /// <list type="bullet">
    /// <item>the cabecera of a FRAME (fondo, post) is placed when the front on its left is whole or ends in a loaded tramo, or the
    /// front on its right is whole or starts with a loaded tramo. The two ends of the rack have one front only;</item>
    /// <item>the INTERMEDIATE cabecera at a boundary between two tramos is placed when one of the two is loaded.</item>
    /// </list>
    /// <para>
    /// The frontal of that fondo, the planta, the lateral cortes, the BOM and the separadores between fondos
    /// (<see cref="SelectiveSeparadorPlan"/>) ask here; none of them decides it again. What is answered is what is DRAWN: nothing
    /// is erased from the design, so a cabecera with a recipe of its own keeps it and draws it again when a larguero reaches it.
    /// </para>
    /// Pure — no AutoCAD.
    /// </summary>
    public sealed class SelectiveCabeceraPresence
    {
        private readonly IReadOnlyList<SelectiveMedioFrente.Tramo>[][] tramos; // [fondo][front]; null = a whole front

        private SelectiveCabeceraPresence(IReadOnlyList<SelectiveMedioFrente.Tramo>[][] tramos)
        {
            this.tramos = tramos;
        }

        /// <summary>The presence of every cabecera of <paramref name="system"/>, on the master grid of the rack.</summary>
        public static SelectiveCabeceraPresence Of(SelectiveRackSystem system, RackCatalog catalog)
            => Of(system, catalog, system == null ? null : SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs);

        /// <summary>The same, for a caller that already resolved the grid (<paramref name="troquelXs"/>, one per front): the
        /// tramos are resolved here with the very numbers that caller draws them with.</summary>
        public static SelectiveCabeceraPresence Of(SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> troquelXs)
        {
            var count = system == null ? 0 : SelectiveDepthLayout.Count(system);
            var fondos = new IList<SelectiveBay>[count];
            for (var k = 0; k < count; k++)
            {
                fondos[k] = SelectiveDepthLayout.BaysOfFondo(system, k);
            }

            return new SelectiveCabeceraPresence(Resolve(fondos, catalog, troquelXs));
        }

        /// <summary>The presence of the cabeceras of ONE face: the fondo a frontal draws (<paramref name="bays"/>), as fondo 0.</summary>
        public static SelectiveCabeceraPresence OfFace(IList<SelectiveBay> bays, RackCatalog catalog, IReadOnlyList<double> troquelXs)
            => new SelectiveCabeceraPresence(Resolve(new[] { bays }, catalog, troquelXs));

        private static IReadOnlyList<SelectiveMedioFrente.Tramo>[][] Resolve(
            IReadOnlyList<IList<SelectiveBay>> fondos, RackCatalog catalog, IReadOnlyList<double> troquelXs)
        {
            var result = new IReadOnlyList<SelectiveMedioFrente.Tramo>[fondos.Count][];
            for (var k = 0; k < fondos.Count; k++)
            {
                var bays = fondos[k];
                var row = new IReadOnlyList<SelectiveMedioFrente.Tramo>[bays?.Count ?? 0];
                for (var i = 0; i < row.Length; i++)
                {
                    // A front beyond the grid given has no troquel to resolve its tramos with: it stays a whole front.
                    row[i] = troquelXs != null && i < troquelXs.Count
                        ? SelectiveMedioFrente.Resolve(
                            bays[i], troquelXs[i], SelectivePostGeometry.BeamProfileStartX(catalog, bays[i], SelectiveRackDefaults.View))
                        : null;
                }

                result[k] = row;
            }

            return result;
        }

        /// <summary>The tramos of a front of a fondo as they are drawn; null when the front is whole (not split, or a split that
        /// does not fit) or does not exist.</summary>
        public IReadOnlyList<SelectiveMedioFrente.Tramo> Tramos(int fondo, int front)
            => fondo >= 0 && fondo < tramos.Length && front >= 0 && front < tramos[fondo].Length ? tramos[fondo][front] : null;

        /// <summary>Whether fondo <paramref name="fondo"/> has a frame at post <paramref name="post"/>: a fondo of C fronts has
        /// the posts 0..C (a shorter fondo drops out of the far posts of a corner layout).</summary>
        public bool Reaches(int fondo, int post)
            => fondo >= 0 && fondo < tramos.Length && post >= 0 && post <= tramos[fondo].Length;

        /// <summary>Whether the cabecera of the frame <c>(fondo, post)</c> is placed: the fondo reaches the post and a larguero of
        /// that fondo arrives there, from the front on its left or from the front on its right.</summary>
        public bool Frame(int fondo, int post)
        {
            if (!Reaches(fondo, post))
            {
                return false;
            }

            var fronts = tramos[fondo].Length;
            if (fronts == 0)
            {
                return true; // a fondo with no fronts has no tramo to read: as always
            }

            return (post > 0 && Arrives(tramos[fondo][post - 1], atItsEnd: true))
                   || (post < fronts && Arrives(tramos[fondo][post], atItsEnd: false));
        }

        /// <summary>
        /// Whether a larguero of the front <paramref name="front"/> of the fondo reaches the frame at post <paramref name="post"/>,
        /// one of its two (its left post is <paramref name="front"/>, its right one <paramref name="front"/> + 1): always in a whole
        /// front; in a split one, when the tramo next to that post is loaded. False for a front the fondo does not have and for a
        /// post that is not one of its two. <see cref="Frame"/> is this for either of the two fronts of the post; the lateral corte
        /// of a post asks it for EACH of them, so it shows the levels, the tarimas, the topes and the parrillas of the front that
        /// reaches the post and not those of a neighbour whose tramo next to it is empty (decisions §35).
        /// </summary>
        public bool FrontArrives(int fondo, int front, int post)
        {
            if (fondo < 0 || fondo >= tramos.Length || front < 0 || front >= tramos[fondo].Length)
            {
                return false;
            }

            return (post == front || post == front + 1) && Arrives(tramos[fondo][front], atItsEnd: post == front + 1);
        }

        /// <summary>
        /// The two ENDS of the line of post <paramref name="post"/>, and whether the cabecera of each is placed. The fondos are ordered
        /// along the depth: the LOW end is the first fondo that reaches the post —its front post is the front of the line— and the HIGH
        /// end the last one —its back post is the back—. A bota of the line stands on one of those two cabeceras and does not move to
        /// another fondo: where the cabecera is not placed, neither is its bota (A12-INV-04), in the planta, in the lateral corte and
        /// in the frontal of EVERY fondo, which shows the botas of the line (H-7, decisions §30). No fondo reaches the post: neither.
        /// </summary>
        public (bool Low, bool High) LineEnds(int post)
        {
            var first = -1;
            var last = -1;
            for (var k = 0; k < tramos.Length; k++)
            {
                if (!Reaches(k, post))
                {
                    continue;
                }

                if (first < 0) first = k;
                last = k;
            }

            return first < 0 ? (false, false) : (Frame(first, post), Frame(last, post));
        }

        /// <summary>Whether the intermediate cabecera of a split front is placed: the one at the boundary between the tramos
        /// <paramref name="boundary"/> − 1 and <paramref name="boundary"/> (1..N−1), when one of the two is loaded.</summary>
        public bool Intermediate(int fondo, int front, int boundary)
        {
            var split = Tramos(fondo, front);
            return split != null && boundary >= 1 && boundary < split.Count
                   && (split[boundary - 1].Loaded || split[boundary].Loaded);
        }

        /// <summary>How many cabeceras are NOT placed: the frames a fondo reaches and no larguero of it does, and the boundaries
        /// between two empty tramos. 0 in a rack with no split front. For the window, which says why its count went down.</summary>
        public int NotPlaced
        {
            get
            {
                var count = 0;
                for (var k = 0; k < tramos.Length; k++)
                {
                    for (var post = 0; post <= tramos[k].Length; post++)
                    {
                        if (!Frame(k, post)) count++;
                    }

                    for (var front = 0; front < tramos[k].Length; front++)
                    {
                        var split = tramos[k][front];
                        for (var boundary = 1; split != null && boundary < split.Count; boundary++)
                        {
                            if (!Intermediate(k, front, boundary)) count++;
                        }
                    }
                }

                return count;
            }
        }

        // A larguero of the front reaches one of its two frames: always in a whole front; in a split one, when the tramo next to
        // that frame is loaded.
        private static bool Arrives(IReadOnlyList<SelectiveMedioFrente.Tramo> split, bool atItsEnd)
            => split == null || split.Count == 0 || split[atItsEnd ? split.Count - 1 : 0].Loaded;
    }
}
