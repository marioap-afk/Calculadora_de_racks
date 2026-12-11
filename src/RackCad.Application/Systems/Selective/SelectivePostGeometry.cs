using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The X positions of a resolved selective run's N+1 posts, shared by the FRONTAL and LATERAL builders so
    /// both views line up on the same run. post[i+1] = post[i] + beamLength + 2*(troquelX + inicioPerfilX),
    /// where troquelX (post's larguero troquel) slides with the post peralte and inicioPerfilX is the ménsula
    /// overhang. Pure; the only catalog reads are the parametric connection-point values (the X, and the Y of the troquel).
    /// </summary>
    public static class SelectivePostGeometry
    {
        public static SelectivePostLayout Compute(SelectiveRackSystem system, RackCatalog catalog)
        {
            var view = SelectiveRackDefaults.View;
            var troquel = catalog?.ConnectionLayout.FindConnectionLayout(system.PostId, SelectiveRackDefaults.PostBeamPoint, view);

            // Each post's larguero troquel X slides with ITS OWN peralte (per-post), so posts of different peralte
            // land correctly and the bay between them absorbs both troquel offsets. Resolved ONCE per post up
            // front: the loop below reads interior posts 3 times, and every resolve allocated a parameter
            // Dictionary. (One Dictionary per post is kept on purpose — reusing a mutated one would rely on
            // ResolveX never retaining the reference.)
            //
            // The Y of that troquel travels with its X (I-72, decisions §36): what bolts to the troquel of the larguero and
            // measures from it —the first row of the desviador— reads it HERE, from the post this rack draws, and does not name
            // the hook of a post by itself.
            var troquelXs = new List<double>(system.Bays.Count + 1);
            var troquelYs = new List<double>(system.Bays.Count + 1);
            for (var i = 0; i <= system.Bays.Count; i++)
            {
                var peralte = PostPeralteAt(system, i);
                if (system.HeaderConstruction == FrameConstruction.StructuralBolted)
                {
                    var header = SelectiveCabeceraAuthority.UsableCustomAt(system, 0, i);
                    var id = header?.LeftPost?.PostCatalogId ?? SelectiveCabeceraAuthority.StructuralPostAt(system, catalog, i);
                    var point = catalog.ConnectionLayout.FindConnectionLayout(id, HeaderConstructionRules.StructuralBolted.PostBeamPoint, view)
                        ?? throw new RackCad.Application.Systems.Shared.RackOutputBlockedException("Falta el troquel frontal de " + id + ".");
                    troquelXs.Add(point.LocalX);
                    troquelYs.Add(point.LocalY);
                }
                else
                {
                    var parameters = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = peralte };
                    troquelXs.Add(ResolveX(troquel, parameters));
                    troquelYs.Add(ResolveY(troquel, parameters));
                }
            }

            var xs = new List<double> { 0.0 };
            for (var b = 0; b < system.Bays.Count; b++)
            {
                var bay = system.Bays[b];
                var inicioX = BeamProfileStartX(catalog, bay, view);
                // post b's RIGHT troquel + post b+1's LEFT troquel, each with its own peralte. Same expression
                // SHAPE as before the precompute, so the floating-point sums stay bit-identical.
                xs.Add(xs[xs.Count - 1] + bay.BeamLength + (troquelXs[b] + inicioX) + (troquelXs[b + 1] + inicioX));
            }

            return new SelectivePostLayout(xs, troquelXs, troquelYs);
        }

        /// <summary>
        /// I-75: how much post <paramref name="postIndex"/> rises above its cabecera on the FRONT (<paramref name="back"/> false: the
        /// front post of fondo 0) or the BACK face (the back post of the last fondo); 0 = none. The cabecera keeps its height.
        /// </summary>
        public static double PostExtensionAt(SelectiveRackSystem system, int postIndex, bool back)
        {
            var list = back ? system?.PostBackExtensions : system?.PostFrontExtensions;
            return list != null && postIndex >= 0 && postIndex < list.Count && list[postIndex] > 0.0 ? list[postIndex] : 0.0;
        }

        /// <summary>The effective PERALTE of post <paramref name="postIndex"/>: its resolved per-post value, else the run peralte.</summary>
        public static double PostPeralteAt(SelectiveRackSystem system, int postIndex)
            => system != null && postIndex >= 0 && postIndex < system.PostPeraltes.Count && system.PostPeraltes[postIndex] > 0.0
                ? system.PostPeraltes[postIndex]
                : system?.PostPeralte ?? 0.0;

        /// <summary>
        /// The effective PERALTE a post WOULD have with <paramref name="postPeralte"/> as its per-post value: that value when
        /// positive, else the run peralte. It is the rule of <see cref="PostPeralteAt"/> for a per-post value that is not in
        /// <paramref name="system"/> yet — the scalar an EDIT precomputes and writes at MUTATE (I-53, contract §6.7). The two
        /// are pinned to each other by test; <see cref="PostPeralteAt"/> itself is left untouched, since the drawing reads it.
        /// </summary>
        public static double PostPeralteFor(SelectiveRackSystem system, double postPeralte)
            => postPeralte > 0.0 ? postPeralte : system?.PostPeralte ?? 0.0;

        /// <summary>Height of post <paramref name="postIndex"/> in fondo 0 = the tallest of the (up to two) bays it
        /// bounds; empty bays fall back to fondo 0's own tallest bay (not the overall system height, which a taller
        /// OTHER fondo could inflate), so the frontal and fondo 0's lateral agree.</summary>
        public static double PostHeight(SelectiveRackSystem system, int postIndex)
        {
            var fondo0Max = MaxBayHeight(system.Bays);
            return PostHeight(system.Bays, postIndex, fondo0Max > 0.0 ? fondo0Max : system.Height);
        }

        private static double MaxBayHeight(IList<SelectiveBay> bays)
        {
            var h = 0.0;
            if (bays == null) return h;
            foreach (var bay in bays)
            {
                if (bay.Height > h) h = bay.Height;
            }

            return h;
        }

        /// <summary>
        /// La altura de referencia de UN fondo cuando su poste no limita con ninguna bahia: la mas alta de sus bahias,
        /// y si no tiene ninguna, la del sistema. Es la misma regla que ya aplicaban el lateral y el BOM por su
        /// cuenta; vive aqui para que la semilla de "Personalizar" no invente una tercera (AGENTS: una regla en un
        /// solo sitio).
        /// </summary>
        public static double FallbackHeight(IList<SelectiveBay> bays, double systemHeight)
        {
            var h = MaxBayHeight(bays);
            return h > 0.0 ? h : systemHeight;
        }

        /// <summary>
        /// La Y del nivel de carga MAS ALTO que toca el poste <paramref name="postIndex"/> dentro de esas bahias (las
        /// dos que limita, como mucho); 0 si ninguna. PURA: no lee el sistema completo, asi que sirve igual para el
        /// fondo 0 que para cualquier otro (I-43, gate 8.6E).
        /// <para>
        /// Es la referencia de la validacion SEVERA: una cabecera por debajo de este valor dejaria el larguero o la
        /// tarima superiores sobresaliendo por encima del poste.
        /// </para>
        /// </summary>
        public static double TopLevelYAtPost(IList<SelectiveBay> bays, int postIndex)
        {
            if (bays == null) return 0.0;

            var top = 0.0;
            void Consider(int bayIndex)
            {
                if (bayIndex < 0 || bayIndex >= bays.Count) return;
                foreach (var level in bays[bayIndex].Levels)
                {
                    if (level.Y > top) top = level.Y;
                }
            }

            Consider(postIndex - 1); // la bahia a la izquierda del poste
            Consider(postIndex);     // y la de la derecha
            return top;
        }

        /// <summary>Height of post <paramref name="postIndex"/> WITHIN a given fondo's bays = the tallest of the (up to
        /// two) bays it bounds there; falls back to <paramref name="fallbackHeight"/> when both are absent/empty (e.g. a
        /// column). Lets each fondo of a doble-profundidad rack carry its own cabecera height.</summary>
        public static double PostHeight(IList<SelectiveBay> bays, int postIndex, double fallbackHeight)
        {
            var h = 0.0;
            if (postIndex - 1 >= 0 && postIndex - 1 < bays.Count && bays[postIndex - 1].Height > h) h = bays[postIndex - 1].Height; // bay to the left
            if (postIndex >= 0 && postIndex < bays.Count && bays[postIndex].Height > h) h = bays[postIndex].Height;                // bay to the right
            return h > 0.0 ? h : fallbackHeight;
        }

        /// <summary>
        /// The bay's INICIO_PERFIL X (ménsula overhang from the hook to the profile start); 0 if unset.
        /// Uses the level whose beam GOVERNED the bay length (the widest) — with mixed beam types per bay,
        /// another level's overhang would misplace the posts for the beam that actually spans them.
        /// Public so a "medio frente" can place its intermediate post at the special larguero's far hook.
        /// </summary>
        public static double BeamProfileStartX(RackCatalog catalog, SelectiveBay bay, string view)
        {
            if (bay.Levels.Count == 0)
            {
                return 0.0;
            }

            var level = bay.Levels[0];
            if (!string.IsNullOrEmpty(bay.GoverningBeamId))
            {
                foreach (var candidate in bay.Levels)
                {
                    if (string.Equals(candidate.BeamId, bay.GoverningBeamId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        level = candidate;
                        break;
                    }
                }
            }

            var entry = catalog?.ConnectionLayout.FindConnectionLayout(level.BeamId, SelectiveRackDefaults.BeamProfileStartPoint, view);
            var beamParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = level.BeamPeralte };
            return ResolveX(entry, beamParams);
        }

        /// <summary>The larguero's INICIO_PERFIL Y (the escalón height above the troquel where a pallet rests) for a
        /// given beam id + peralte; 0 if unset. Public so the pallet visual reference can sit a tarima on the load surface.</summary>
        public static double BeamProfileStartY(RackCatalog catalog, string beamId, double beamPeralte, string view)
        {
            var entry = catalog?.ConnectionLayout.FindConnectionLayout(beamId, SelectiveRackDefaults.BeamProfileStartPoint, view);
            var beamParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = beamPeralte };
            return Resolve(entry, beamParams).Y;
        }

        /// <summary>Resolve a connection point to (X,Y) for the given block parameters, applying both slopes.</summary>
        public static Point2D Resolve(ConnectionLayoutEntry entry, IReadOnlyDictionary<string, double> parameters)
        {
            return entry == null
                ? new Point2D(0.0, 0.0)
                : new Point2D(ResolveX(entry, parameters), ResolveY(entry, parameters));
        }

        /// <summary>X of a connection point resolved for the given block parameters (X = localX + slope*paramX).</summary>
        private static double ResolveX(ConnectionLayoutEntry entry, IReadOnlyDictionary<string, double> parameters)
        {
            if (entry == null)
            {
                return 0.0;
            }

            var x = entry.LocalX;
            if (entry.LocalXPorParam != 0.0 && !string.IsNullOrWhiteSpace(entry.ParamX)
                && parameters != null && parameters.TryGetValue(entry.ParamX, out var value))
            {
                x += entry.LocalXPorParam * value;
            }

            return x;
        }

        /// <summary>Y of a connection point resolved for the given block parameters (Y = localY + slope*paramY).</summary>
        private static double ResolveY(ConnectionLayoutEntry entry, IReadOnlyDictionary<string, double> parameters)
        {
            if (entry == null)
            {
                return 0.0;
            }

            var y = entry.LocalY;
            if (entry.LocalYPorParam != 0.0 && !string.IsNullOrWhiteSpace(entry.ParamY)
                && parameters != null && parameters.TryGetValue(entry.ParamY, out var value))
            {
                y += entry.LocalYPorParam * value;
            }

            return y;
        }
    }

    /// <summary>Result of <see cref="SelectivePostGeometry.Compute"/>: the N+1 post Xs and each post's larguero troquel (X and Y).</summary>
    public sealed class SelectivePostLayout
    {
        public SelectivePostLayout(IReadOnlyList<double> postXs, IReadOnlyList<double> troquelXs, IReadOnlyList<double> troquelYs)
        {
            PostXs = postXs;
            TroquelXs = troquelXs;
            TroquelYs = troquelYs;
        }

        public IReadOnlyList<double> PostXs { get; }

        /// <summary>The larguero troquel X of each post (N+1), sliding with that post's own peralte.</summary>
        public IReadOnlyList<double> TroquelXs { get; }

        /// <summary>
        /// The Y of the first larguero troquel of each post (N+1): the hook of the post the rack draws there, formed or structural
        /// (I-72, decisions §36). The first row of the desviador measures from it.
        /// </summary>
        public IReadOnlyList<double> TroquelYs { get; }
    }
}
