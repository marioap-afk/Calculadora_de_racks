using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.PushBack
{
    /// <summary>
    /// The rear pallet-stop ("larguero tope") of a Push Back system: one stop per front and load level at the HIGH
    /// (rear) end, active by default and deactivable through <see cref="PushBackRearTopeConfig.OffCells"/>. Which
    /// catalog TOPE variant is placed is chosen by the user and resolved by <see cref="ResolvePieceId"/> (PB-005);
    /// <see cref="TopePieceId"/> is only the default. It uses the CANONICAL Selective tope rule
    /// (<see cref="SelectiveTopePlacement"/>): it rises above the rear larguero and snaps to the post's TROQUEL grid, with
    /// SAQUE and LONGITUD. Planta draws top-down and keeps the frente Y (no rise-and-snap). Counted on its own
    /// (<see cref="HeaderBlockRole.Tope"/>), one physical piece per active cell across the lateral/rear-frontal/planta.
    /// </summary>
    public sealed class PushBackRearTopeBuilder
    {
        /// <summary>The DEFAULT rear-stop piece. Selectable variants are resolved by <see cref="ResolvePieceId"/>.</summary>
        public const string TopePieceId = "LARGUERO_ESCALON_TOPE_DE_3";

        /// <summary>
        /// PB-005 (I-32) — THE rule that picks the rear-stop piece, so the three views and the BOM cannot disagree.
        /// The configured id wins when the CURRENT catalog lists it as a TOPE; anything else — blank (every legacy
        /// document), an unknown id, a renamed row, a piece of another family — falls back to <see cref="TopePieceId"/>.
        ///
        /// Falling back rather than honouring a blank is deliberate: a blank id would resolve to no block at all and
        /// the rack would silently lose every stop in the drawing AND an empty ProfileId in the BOM.
        /// </summary>
        public static string ResolvePieceId(RackCatalog catalog, PushBackRearTopeConfig config)
            => ResolvePieceId(catalog, config, HeaderConstructionRules.Formed);

        /// <summary>
        /// PB-005 with the cabecera type of the rack (I-72 A-16): the configured id wins as above; anything else falls back to
        /// <see cref="DefaultPieceId"/> of <paramref name="rules"/>, which is <see cref="TopePieceId"/> on a formed rack.
        /// </summary>
        public static string ResolvePieceId(RackCatalog catalog, PushBackRearTopeConfig config, HeaderConstructionRules rules)
        {
            var requested = config?.PieceId;
            if (!string.IsNullOrWhiteSpace(requested))
            {
                var known = catalog?.SafetyElements?.Any(entry => entry != null
                    && string.Equals(entry.Id, requested, StringComparison.OrdinalIgnoreCase)
                    && SelectiveSafetyDefaults.IsType(entry.Type, SelectiveSafetyDefaults.TopeType)) ?? false;
                if (known)
                {
                    return requested.Trim();
                }
            }

            return DefaultPieceId(catalog, rules);
        }

        /// <summary>
        /// I-72 A-16 — the rear-stop piece of a side with no type of its own (every new rack, every document without one). Formed:
        /// <see cref="TopePieceId"/>, as always. Structural: the first TOPE variant of the catalog that goes on a CPS post
        /// (<see cref="HeaderConstructionRules.TopeFits"/>) — the poste tope today, the piece the Owner tested on the Selectivo
        /// (decisions §46) —, so that a new structural Push Back draws its stop without a choice, as the Selectivo of A-15 does.
        /// <see cref="TopePieceId"/> when the catalog has none: then no stop is placed (<see cref="Available"/>).
        /// </summary>
        public static string DefaultPieceId(RackCatalog catalog, HeaderConstructionRules rules)
        {
            var construction = rules ?? HeaderConstructionRules.Formed;
            if (construction.TopeFits(catalog, TopePieceId))
            {
                return TopePieceId;
            }

            return SelectiveSafetyFamilies.VariantsOfType(catalog?.SafetyElements, SelectiveSafetyDefaults.TopeType)
                       .FirstOrDefault(variant => construction.TopeFits(catalog, variant.Id))?.Id
                   ?? TopePieceId;
        }

        /// <summary>
        /// Whether the rear stop of this side goes on the posts of its rack: «Ninguno» has nothing to place, and any piece goes on
        /// a formed post.
        /// <para>
        /// I-72 A-10 answered NO for every rack of structural cabeceras: the stops of the catalog were for the formed post. A-16
        /// (Owner 2026-12-08: «Funciona bien, falta agregarlo al pushback», decisions §46): the piece of the side is placed when it
        /// goes on a CPS post (<see cref="HeaderConstructionRules.TopeFits"/>), the same question the Selectivo asks since A-15. A
        /// piece that does not, such as the larguero tope chosen by hand, is kept and not placed.
        /// </para>
        /// </summary>
        public static bool Available(PushBackSystem system, RackCatalog catalog)
        {
            var config = system?.RearTope ?? new PushBackRearTopeConfig();
            if (system?.Structure == null || config.IsNone)
            {
                return true;
            }

            var rules = PushBackTroquelGrid.Rules(system.Structure);
            return rules.TopeFits(catalog, ResolvePieceId(catalog, config, rules));
        }

        /// <summary>
        /// THE physical question of the rear stop: is one placed at (<paramref name="front"/>, <paramref name="level"/>)
        /// of this side? It is <see cref="Available"/> plus the intent of the user
        /// (<see cref="PushBackRearTopeConfig.Draws"/>), and it is what the three views, the BOM, the supports of a run
        /// and the draft of the window consume — all of them, so that they cannot disagree. The smoke of I-72 A-8 found
        /// them disagreeing (H-5): the BOM asked the configuration alone and counted a stop no view drew.
        /// </summary>
        public static bool Places(PushBackSystem system, RackCatalog catalog, int front, int level)
            => Available(system, catalog) && (system?.RearTope ?? new PushBackRearTopeConfig()).Draws(front, level);

        /// <summary>
        /// Extra rise of the rear tope ABOVE the canonical Selective rise-and-snap (PB-VAL-03: the Owner measured the tope
        /// sitting exactly 4" too low in AutoCAD). It is exactly TWO <see cref="SelectiveRackDefaults.TroquelPaso"/> steps,
        /// so the tope stays on the very same TROQUEL grid the Selective snap lands on — the snap rule is preserved by
        /// construction, not bypassed. Elevation views only; PLANTA has no elevation. On a CPS post (I-72 A-16) the grid goes every
        /// 4 in, so these 4 in are ONE step of it and the stop stays on a troquel too.
        /// </summary>
        public const double ExtraRise = 2.0 * SelectiveRackDefaults.TroquelPaso;

        /// <summary>True when <paramref name="view"/> is the top view (which keeps the frente Y, no rise-and-snap).</summary>
        public static bool IsPlanta(string view) => string.Equals(view, "PLANTA", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// La mano del TOPE: siempre la CONTRARIA a la de su larguero alto, en cualquier vista. El bloque se monta
        /// asi contra el escalon, y por eso los dos se invierten juntos.
        ///
        /// <para>
        /// I-42 (correccion aislada 5B): en las vistas de elevacion esto era una CONSTANTE, asi que el tope no
        /// seguia a su larguero cuando la mano de este cambiaba. En el marco identidad las dos expresiones dan el
        /// mismo valor —por eso nadie lo notaba—, pero en cuanto el larguero deja de ir siempre espejado la
        /// constante se queda atras. Ahora hay una sola relacion, y el tope hereda lo que decida el larguero.
        /// </para>
        /// </summary>
        public static bool Mirrored(string view, bool beamMirroredX)
            => IsFrontal(view) ? ElevationMirrored : !beamMirroredX;

        /// <summary>
        /// El corte FRONTAL mira la retícula TRANSVERSAL: ahi el espejo de una pieza no habla del escalon del
        /// larguero alto —que se ve de canto— sino del eje de la linea. Su orientacion es la que el dueño valido y
        /// no la toca esta correccion; la relacion «el tope va contrario a su larguero» gobierna las vistas de
        /// PROFUNDIDAD, que son donde esa mano se ve.
        /// </summary>
        private static bool IsFrontal(string view)
            => string.Equals(view, "FRONTAL", StringComparison.OrdinalIgnoreCase);

        /// <summary>The rear tope's mirror in the elevation views. Owner decision (2026-07-24): the inverse of 10d8eeb.</summary>
        public const bool ElevationMirrored = false;

        /// <summary>
        /// LA X DE MUNDO DEL TOPE: su ORIGEN —con el que mata— sobre el punto medido del poste, y el signo de ese
        /// desplazamiento lo pone el espejo DEL TOPE, no el de ninguna otra pieza.
        ///
        /// <para>
        /// Es el contrato que el SELECTIVO ya aplica y el dueño valida desde siempre
        /// (<c>SelectiveLateralBuilder</c>: <c>mateX = AtFront ? postX + troquel.X : postX - troquel.X</c>, y esos dos
        /// casos son exactamente los que llevan <c>Mirror = true</c> y <c>Mirror = false</c>). El punto medido es un
        /// SEMIANCHO del poste: se mide hacia el lado al que mira la pieza, asi que espejar la pieza cambia el lado.
        /// </para>
        /// <para>
        /// I-42 (correccion aislada 5D): el Push Back tomaba el signo del espejo de la COLOCACION, que en el marco de
        /// una cama es una constante. Mientras el tope tambien iba siempre sin espejo las dos coincidian; desde 5B el
        /// tope puede ir espejado y entonces el bloque quedaba dibujado con su origen del lado contrario — desplazado
        /// exactamente DOS veces el punto medido (2 x 0.875" = 1.75"), que es lo que el dueño midio en AutoCAD. No es
        /// una constante nueva: es el mismo desplazamiento de siempre, con el signo que le corresponde.
        /// </para>
        /// <para>
        /// El PUNTO FISICO DE CONTACTO queda fijo: espejar el tope ya no lo mueve, porque la X compensa el cambio de
        /// lado. La posicion semantica cerrada en la ronda 4B se conserva intacta alli donde el tope va sin espejo,
        /// que es lo que aquella ronda midio.
        /// </para>
        /// </summary>
        public static double AnchorX(double columnX, double anchorLocalX, bool topeMirrored)
            => columnX + (topeMirrored ? anchorLocalX : -anchorLocalX);

        /// <summary>
        /// Owner decision (2026-07-24) — the rear tope's world ANCHOR: the vertical axis of the POST's
        /// <c>TROQUEL_SEPARADOR</c> (<see cref="DynamicRackDefaults.SeparatorPostPoint"/>), resolved for the post's own
        /// PERALTE and transformed by the mirror, exactly as the Selective lateral anchors its own topes and separators.
        ///
        /// It is explicitly NOT the rear beam's contact points and NOT the raw placement X: the stop belongs to the post,
        /// not to the beam. PLANTA takes the point measured in the PLANTA view (whose Y runs with the depth and depends
        /// on the peralte); the elevations take the LATERAL/FRONTAL one. Returns null when the catalog carries no such
        /// row for the post — a missing mate is a missing physical contract and must never degrade to the insertion point.
        /// </summary>
        public static Point2D? SeparatorAnchorLocal(RackCatalog catalog, string postId, double postPeralte, string view)
            => PostAnchorLocal(catalog, postId, postPeralte, view);

        /// <summary>
        /// Owner decision (2026-07-24, final) — WHICH post point anchors the rear tope in each view, audited against the
        /// real rows of <c>connection-layout.csv</c>:
        /// <list type="bullet">
        /// <item>LATERAL → <c>TROQUEL_SEPARADOR</c>: the stop sits on the separator's vertical axis, and its elevation
        /// grid is measured from that same point (never from <c>TROQUEL_LARGUERO</c>, which the post does not even
        /// publish in this view).</item>
        /// <item>FRONTAL → <c>TROQUEL_TOPE</c>: the post's own stop hole, whose X follows the post PERALTE.</item>
        /// <item>PLANTA → <c>TROQUEL_TOPE</c> measured in PLANTA, whose depth offset follows the post PERALTE — not the
        /// separator's, which points the other way.</item>
        /// </list>
        /// Null when the catalog has no such row: a missing mate is a missing physical contract and never degrades to
        /// the insertion point.
        /// </summary>
        /// <param name="rules">I-72 A-16 — the rules of the cabecera type of the rack; null answers as a formed rack.</param>
        public static Point2D? PostAnchorLocal(
            RackCatalog catalog, string postId, double postPeralte, string view, HeaderConstructionRules rules = null)
        {
            var entry = catalog?.ConnectionLayout.FindConnectionLayout(postId, AnchorPoint(view, rules), view);
            return entry == null
                ? (Point2D?)null
                : SelectivePostGeometry.Resolve(
                    entry,
                    new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = postPeralte });
        }

        /// <summary>The post connection point that anchors the tope in <paramref name="view"/>, on a formed post.</summary>
        public static string AnchorPoint(string view) => AnchorPoint(view, HeaderConstructionRules.Formed);

        /// <summary>
        /// The post connection point that anchors the tope in <paramref name="view"/>. Formed: the points above. A piece that goes
        /// by a point of its own (I-72 A-16, a CPS post): <see cref="HeaderConstructionRules.TopePostPoint"/>, the <c>TROQUEL</c>
        /// the larguero hangs from, in every view — the CPS publishes no other.
        /// </summary>
        public static string AnchorPoint(string view, HeaderConstructionRules rules)
        {
            if (rules?.TopePieceMatePoint != null)
            {
                return rules.TopePostPoint;
            }

            return string.Equals(view, "LATERAL", StringComparison.OrdinalIgnoreCase)
                ? DynamicRackDefaults.SeparatorPostPoint
                : TopePostPoint;
        }

        /// <summary>The post's own stop hole. Never <c>TROQUEL_LARGUERO</c>: that one places a BEAM, not a stop.</summary>
        public const string TopePostPoint = "TROQUEL_TOPE";

        /// <summary>
        /// Owner clarification (2026-07-25) — the <c>LARGUERO_ESCALON_TOPE_DE_3</c> block mates by its ORIGIN: its
        /// insertion point IS its mate point, so the block publishes no connection point of its own. Placing the stop is
        /// therefore "put its origin exactly on the POST's TROQUEL_TOPE, in world coordinates".
        ///
        /// This resolves that world point from the plan itself: it picks the POST instance nearest to
        /// <paramref name="near"/> (the rear beam being served) and transforms the post's measured local point by that
        /// post's own placement, mirror included. Using the post from the plan — instead of the beam's insertion, which
        /// is what placed the stop on the larguero troquel — is the whole correction.
        ///
        /// Null when the catalog has no such row or the plan carries no post: never a fallback to an insertion point.
        /// </summary>
        public static Point2D? PostMateWorld(
            RackCatalog catalog, string postId, double postPeralte, string view,
            IEnumerable<HeaderBlockInstance> planInstances, Point2D near, HeaderConstructionRules rules = null)
        {
            var local = PostAnchorLocal(catalog, postId, postPeralte, view, rules);
            if (!local.HasValue || planInstances == null)
            {
                return null;
            }

            HeaderBlockInstance post = null;
            var best = double.MaxValue;
            foreach (var instance in planInstances)
            {
                if (instance == null || instance.Role != HeaderBlockRole.Post)
                {
                    continue;
                }

                var dx = instance.Insertion.X - near.X;
                var dy = instance.Insertion.Y - near.Y;
                var distance = dx * dx + dy * dy;
                if (distance < best)
                {
                    best = distance;
                    post = instance;
                }
            }

            if (post == null)
            {
                return null;
            }

            return new Point2D(
                post.Insertion.X + (post.MirroredX ? -local.Value.X : local.Value.X),
                post.Insertion.Y + local.Value.Y);
        }

        /// <summary>
        /// The rear tope Y in an ELEVATION view: the canonical Selective rise-and-snap plus <see cref="ExtraRise"/>, on the grid of
        /// <paramref name="pitch"/> — the 2 in of the formed post by default, the 4 in of the CPS (I-72 A-16).
        /// </summary>
        public static double ElevationY(double troquelMateY, double largueroY, double pitch = SelectiveRackDefaults.TroquelPaso)
            => SelectiveTopePlacement.SnapY(troquelMateY, largueroY, pitch) + ExtraRise;

        /// <summary>Rear topes in the LATERAL view (rise-and-snap above the rear beam of each active cell of the front).</summary>
        /// <param name="levels">
        /// I-42 — los NIVELES a materializar, o null para todos (que es lo que hace cualquier llamador anterior a la
        /// iniciativa). Un rack compuesto lo necesita porque un nivel puede pertenecer a una cama corrida y no a la de
        /// este lado: sin el filtro, la celda emitiria dos veces la misma pieza fisica.
        /// </param>
        public IReadOnlyList<HeaderBlockInstance> BuildLateral(
            PushBackSystem system, RackCatalog catalog, int frontIndex, DynamicRackFront front = null,
            IReadOnlyCollection<int> levels = null)
            => Build(system, catalog, frontIndex, front, "LATERAL", levels);

        /// <summary>Rear topes in <paramref name="view"/>. LATERAL/FRONTAL rise-and-snap; PLANTA keeps the frente Y.</summary>
        /// <param name="levels">
        /// I-42 — los NIVELES a materializar, o null para todos (que es lo que hace cualquier llamador anterior a la
        /// iniciativa). Un rack compuesto lo necesita porque un nivel puede pertenecer a una cama corrida y no a la de
        /// este lado: sin el filtro, la celda emitiria dos veces la misma pieza fisica.
        /// </param>
        public IReadOnlyList<HeaderBlockInstance> Build(
            PushBackSystem system, RackCatalog catalog, int frontIndex, DynamicRackFront front, string view,
            IReadOnlyCollection<int> levels = null)
        {
            var result = new List<HeaderBlockInstance>();
            var structure = system?.Structure;
            if (structure == null)
            {
                return result;
            }

            var rules = PushBackTroquelGrid.Rules(structure);
            var rearTope = system.RearTope ?? new PushBackRearTopeConfig();
            var pieceId = ResolvePieceId(catalog, rearTope, rules);   // PB-005: one rule for the piece, shared by every view
            var block = CatalogLookup.Block(catalog, pieceId, view);
            if (string.IsNullOrWhiteSpace(block))
            {
                return result;
            }

            var saque = rearTope.Saque > 0.0 ? rearTope.Saque : PushBackDefaults.RearTopeSaque;
            var keepFrenteY = IsPlanta(view);
            var troquelMateY = keepFrenteY ? 0.0 : PostTroquelGridBase(structure, catalog, view);
            // Owner decision (2026-07-24): the anchor is the POST's TROQUEL_SEPARADOR axis, in the view's own measured
            // point (PLANTA has its own row, whose Y runs with the depth and depends on the peralte). Never the rear
            // beam's points, never the bare placement.
            var postId = DynamicFrontGeometry.PostId(structure, catalog);
            // I-72 A-16: on a CPS post, its TROQUEL (the rules of the cabecera type say which point).
            var separator = PostAnchorLocal(
                catalog, postId, DynamicFrontGeometry.PostPeralte(structure, catalog, postId), view, rules);

            // El tope cuelga de SU larguero alto, asi que su referencia es la elevacion DERIVADA de ese larguero —
            // la que publica PushBackElevations— y no la que el resolver compartido le dio al nivel. Desde la
            // inversion vertical de I-42 las dos ya no coinciden: medir desde la del resolver dejaba el tope a la
            // altura de un larguero que no esta ahi, y ademas discrepando del corte frontal, que si consume la
            // derivada. Sin entrada para el nivel se conserva la colocacion, que es lo que hace un rack sin camas.
            var highInsertions = PushBackElevations.HighInsertions(system, catalog, front);

            foreach (var placement in PushBackPlacements.Resolve(system, front, catalog)
                         .Where(placement => placement.IsEntrance)
                         .Where(placement => levels == null || levels.Contains(placement.LevelNumber)))
            {
                var levelIndex = placement.LevelNumber - 1;
                if (!Places(system, catalog, frontIndex, levelIndex))
                {
                    continue; // this cell's rear tope is deactivated, or the rack has no stop to place (I-72 A-10)
                }

                if (!separator.HasValue)
                {
                    continue;   // no measured TROQUEL_SEPARADOR: no anchor, and never a raw-placement fallback
                }

                // The stop sits on the POST's separator axis. The post shares the rear beam's column.
                //
                // I-42 (correccion aislada 5D) — el signo del desplazamiento lo pone el espejo DEL TOPE, que es el
                // contrato del Selectivo (ver AnchorX). Antes lo ponia el de la COLOCACION —una constante en el marco
                // de una cama—, asi que un tope espejado quedaba 1.75" del lado contrario.
                // I-72 A-14 — la mano se pregunta por la FRONTERA de la cama, como en su larguero.
                var beamMirrored = DynamicIntermediateBeamGeometry.HandAtDepthX(
                                       structure, PushBackPlacements.RearBoundaryX(system, front, placement))
                                   ?? placement.MirroredX;
                var mirrored = Mirrored(view, beamMirrored);
                var x = AnchorX(placement.X, separator.Value.X, mirrored);
                var beamY = highInsertions.TryGetValue(placement.LevelNumber, out var resolved)
                    ? resolved
                    : placement.Y;
                var y = keepFrenteY
                    ? placement.Y + separator.Value.Y
                    : ElevationY(troquelMateY, beamY, rules.PostPitch);
                // Commercial LONGITUD = the corresponding transverse beam length (per front x level) + the allowance.
                var baseLength = front != null
                    ? PushBackLoadBeamGeometry.CellBeamLength(structure, front, placement.LevelNumber)
                    : placement.BeamLength;
                double? longitud = baseLength > 0.0
                    ? baseLength + SelectiveTopePlacement.LengthAllowance
                    : (double?)null;
                // I-72 A-16 — (x, y) is the point of the POST. A formed stop goes there by its origin; a stop on a CPS post goes
                // there by its own point, reflected with it (the rules of the cabecera type, as the Selectivo of A-15).
                var mate = new Point2D(x, y);
                var at = rules.TopeInsertion(catalog, pieceId, view, mate, mirrored);
                result.Add(SelectiveTopePlacement.Tope(
                    pieceId, block, view, at.X, at.Y, saque, longitud, mirroredX: mirrored, anchor: mate));
            }

            return result;
        }

        /// <summary>
        /// The elevation snap grid's BASE: the Y of the view's own anchor point (see <see cref="AnchorPoint"/>), resolved
        /// with the post's real peralte. Owner decision (2026-07-24): the lateral measures from TROQUEL_SEPARADOR, the
        /// frontal from TROQUEL_TOPE — never from TROQUEL_LARGUERO, and never from another view's row.
        /// </summary>
        /// <summary>
        /// La retícula de troqueles del POSTE en una vista de elevacion: la base sobre la que el tope se ajusta.
        /// Publica porque es parte del contrato vertical del tope y las pruebas lo comprueban contra ella, no contra
        /// una copia — una segunda base seria una segunda autoridad.
        /// </summary>
        public static double PostTroquelGridBase(DynamicRackSystem structure, RackCatalog catalog, string view)
        {
            var postId = DynamicFrontGeometry.PostId(structure, catalog);
            var postPeralte = DynamicFrontGeometry.PostPeralte(structure, catalog, postId);
            return PostAnchorLocal(catalog, postId, postPeralte, view, PushBackTroquelGrid.Rules(structure))?.Y ?? 0.0;
        }
    }
}
