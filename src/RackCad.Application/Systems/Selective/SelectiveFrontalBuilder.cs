using System;
using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Builds the FRONTAL block instances of a RESOLVED selective rack: N+1 cabeceras (posts) with their base
    /// plates, and, per bay, one larguero at every load level. Pure — returns instances the AutoCAD drawer
    /// places. The pallet-driven derivation (beam lengths, level Ys, height) already happened in
    /// <see cref="SelectiveGeometryResolver"/>; this only lays out blocks.
    ///
    /// Geometry: the larguero hooks on the post's TROQUEL_LARGUERO, whose X slides with the post peralte
    /// (the parametric mate: X = localX + slope*peralte). Posts carry troqueles on BOTH sides, so no mirror
    /// is needed. The larguero's LONGITUD is the "A corte" (profile cut length), not the clear span: the
    /// ménsula juts out from each profile end to the hook by INICIO_PERFIL's X. So the far hook lands on the
    /// next post's troquel when post-to-post = larguero length + 2*(troquelX + inicioPerfilX). Beams stretch to
    /// the bay length (LONGITUD) and to each level's peralte (PERALTE); each level sits at its resolved Y.
    /// </summary>
    public sealed class SelectiveFrontalBuilder
    {
        /// <summary>Nested-definition name prefix for the ARRAY grouping of the frontal (see <see cref="BuildPlan"/>).</summary>
        private const string GroupPrefix = "SEL_FRONTAL";

        /// <summary>
        /// The frontal as a structured plan (the ARRAY pattern): identical postes/largueros/placas collapse into ONE
        /// nested block definition referenced at every position, so AutoCAD sets each distinct piece's dynamic
        /// parameters ONCE instead of per piece — the dominant cost when inserting/redrawing many frentes. Geometry is
        /// identical to <see cref="Build"/> (which the WPF preview still consumes flat); the drawer already knows how to
        /// nest <see cref="HeaderRunPlan.Headers"/>.
        /// </summary>
        public HeaderRunPlan BuildPlan(SelectiveRackSystem system, RackCatalog catalog)
            => HeaderInstanceGrouper.Group(Build(system, catalog), GroupPrefix);

        /// <summary>
        /// The frontal of one side of the fondo: the left one (the front face of its cabeceras) unless the system is the view of the right
        /// side (<see cref="SelectiveRackSystem.ViewBackFace"/>, I-78), which shows the largueros, posts and plates of the back face. Both
        /// sides keep the order of the frentes, from left to right as the plan, the matrix and the cuts of the other systems: the right side
        /// is a cut of the rack, not a mirror of it. Each side carries only the largueros of its posts
        /// (<see cref="SelectiveLevel.HasFrontBeam"/>, <see cref="SelectiveLevel.HasBackBeam"/>).
        /// </summary>
        public IReadOnlyList<HeaderBlockInstance> Build(SelectiveRackSystem system, RackCatalog catalog)
            => Build(system, catalog, backFace: system?.ViewBackFace == true);

        /// <summary>
        /// I-75: what the BOM counts the back largueros from — the same geometry with each level's larguero replaced by its back one
        /// (<see cref="SelectiveLevel.BackBeamOrFront"/>), so a level whose back larguero differs from the front one is counted as one of
        /// each instead of two fronts. It is not the drawing of the right side: that is <see cref="Build(SelectiveRackSystem, RackCatalog)"/>
        /// of its view, which also takes the back posts and plates.
        /// </summary>
        public IReadOnlyList<HeaderBlockInstance> BuildBackFace(SelectiveRackSystem system, RackCatalog catalog)
            => Build(system, catalog, backFace: true);

        private IReadOnlyList<HeaderBlockInstance> Build(SelectiveRackSystem system, RackCatalog catalog, bool backFace)
        {
            var instances = new List<HeaderBlockInstance>();

            if (system == null || system.Height <= 0.0 || system.Bays.Count == 0)
            {
                return instances;
            }

            var view = SelectiveRackDefaults.View;

            // I-78: the drawing of the right side also stands on the back posts and plates of its cabeceras. The count of the back
            // largueros (BuildBackFace) reads the largueros only, so it keeps the front ones and cannot fail for a back piece.
            var behind = system.ViewBackFace;

            // I-72 A-7: a larguero that does not bolt to a structural post is not drawn on it.
            SelectiveStructuralBeams.RequireInView(system, catalog);

            // Post X positions + each post's larguero troquel X (per-post; slides with that post's peralte).
            var layout = SelectivePostGeometry.Compute(system, catalog);
            var postX = layout.PostXs;

            // I-72 A-12: a cabecera no larguero of this fondo reaches is not placed, nor what stands on it. ONE authority says
            // which, for this frontal, the planta, the lateral and the BOM.
            var presence = SelectiveCabeceraPresence.OfFace(system.Bays, catalog, layout.TroquelXs);

            var postBlock = Block(catalog, system.PostId, view);
            var defaultPlateId = catalog?.Defaults?.BasePlate;

            // Safety elements at each post, origin coincident with the base plate's origin (the user's rule), on the
            // side that post resolves to. A LATERAL (end-of-row guard, LONGITUD = the total fondo) REPLACES the botas at
            // its frente. In the frontal the guard is seen edge-on (its length goes into the depth).
            var botas = SelectiveSafetyPlacement.EnabledOfType(system, catalog, view, SelectiveSafetyPlacement.BotaType);
            var laterales = SelectiveSafetyPlacement.EnabledOfType(system, catalog, view, SelectiveSafetyPlacement.LateralType);
            var systemDepth = SelectiveDepthLayout.TotalFondoDepth(system);

            // I-72 (H-7, decisions §30): at a frame post this frontal shows the botas of its LINE, whatever its fondo — the near one
            // stands on the cabecera of the first fondo of the line, the far one on the last. This system is the view of ONE fondo, so
            // the rack it is a view of says which of those two cabeceras are placed, as the planta and the corte ask it. A rack of one
            // fondo has both on the post this frontal already draws: nothing to ask.
            var rack = system.ViewOf ?? system;
            var lines = botas.Count > 0 && SelectiveDepthLayout.Count(rack) > 1 ? SelectiveCabeceraPresence.Of(rack, catalog) : null;

            // Blocks.FindBlock is a linear scan and the run repeats the same 1-2 beam/plate ids across ~100
            // levels + 21 plates, so memoize the RESULT of the existing lookup per piece id, scoped to this Build
            // (view is constant here; caching the FirstOrDefault result keeps first-match-wins on duplicate rows,
            // and the comparer matches FindBlock's OrdinalIgnoreCase). Null/blank ids bypass the cache: they keep
            // FindBlock's null result and Dictionary would reject the key.
            var blockByPieceId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string CachedBlock(string pieceId)
            {
                if (string.IsNullOrWhiteSpace(pieceId)) return Block(catalog, pieceId, view);
                if (!blockByPieceId.TryGetValue(pieceId, out var block))
                {
                    block = Block(catalog, pieceId, view);
                    blockByPieceId[pieceId] = block;
                }

                return block;
            }

            // The post of one cabecera with its base plate: structural or formed, as the rack is. ONE branch (ADR-0053) for the posts of
            // the frames and — I-72 A-12 — for the intermediate posts of a «medio frente», which the planta draws and the BOM counts as
            // cabeceras of the rack too (a structural rack drew them here as formed posts). A post of a frame reads its own cabecera
            // (ownCabecera); an intermediate post has none. Returns the plate the safety elements of the post sit on.
            string AddCabeceraPost(int postIndex, bool ownCabecera, Point2D origin, double height, double peralte, string plateId, double platePeralte)
            {
                if (system.HeaderConstruction == FrameConstruction.StructuralBolted)
                {
                    var header = (ownCabecera ? SelectiveCabeceraAuthority.EffectiveCustomAt(system, 0, postIndex) : null)
                        ?? SystemCabecera.BuildStructural(catalog, SelectiveCabeceraAuthority.StructuralPostAt(system, catalog, postIndex),
                            height, SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0));
                    return SystemCabecera.AppendFrontal(
                        instances, header, catalog, origin, behind ? PostSide.Right : PostSide.Left, system.DrawBasePlate);
                }

                AddPostWithPlate(instances, catalog, view, system.PostId, postBlock, CachedBlock, origin,
                    height, peralte, plateId, platePeralte, system.DrawBasePlate);
                return plateId;
            }

            // Cabeceras (posts) + their base plates. Each post is as tall as the tallest bay it touches.
            for (var i = 0; i < postX.Count; i++)
            {
                if (!presence.Frame(0, i))
                {
                    continue; // no larguero reaches this frame: no post, no plate and no bota or protector lateral here
                }

                var origin = new Point2D(postX[i], 0.0);

                // A per-post cabecera (if the user customized it) owns this post's height + base plate, so the frontal
                // post and the lateral corte agree. Without one, the resolved (matrix-driven) height governs.
                var cabecera = i < system.PostCabeceras.Count ? system.PostCabeceras[i] : null;
                var postHeight = cabecera != null && cabecera.Height > 0.0
                    ? cabecera.Height
                    : SelectivePostGeometry.PostHeight(system, i);

                // This post's peralte (its per-post override, else the run default) drives the PERALTE param and plate.
                var postPeralte = SelectivePostGeometry.PostPeralteAt(system, i);

                // Base plate (unless the toggle is off): from this post's cabecera if any, else the run default.
                // PERALTE = the cabecera's manual override, else derived from the post (StandardPeralte).
                var ownPlate = behind ? cabecera?.RightBasePlate : cabecera?.LeftBasePlate;
                var plateId = ownPlate?.PlateCatalogId;
                if (string.IsNullOrWhiteSpace(plateId)) plateId = defaultPlateId;
                var plateEntry = catalog?.BasePlates.FindBasePlate(plateId);
                var platePeralte = ownPlate?.PeralteOverride ?? plateEntry?.StandardPeralte(postPeralte) ?? 0.0;

                // I-75: a railing post rises above its cabecera; seen from the front, the taller of the two posts of the frame shows.
                var railing = Math.Max(SelectivePostGeometry.PostExtensionAt(system, i, back: false), SelectivePostGeometry.PostExtensionAt(system, i, back: true));
                plateId = AddCabeceraPost(i, ownCabecera: true, origin, postHeight + railing, postPeralte, plateId, platePeralte);

                // A LATERAL at this frente replaces the botas; otherwise the botas draw.
                if (SelectiveSafetyPlacement.DrawsAt(laterales, i))
                {
                    SelectiveSafetyPlacement.AppendAtPost(instances, catalog, view, laterales, origin, plateId, i, mirrorAxisX: null, longitud: systemDepth);
                }
                else
                {
                    // A bota stands on its cabecera and does not move to another fondo: the one of an end of the line whose cabecera
                    // is not placed is not drawn here either (A12-INV-04).
                    var ends = lines?.LineEnds(i) ?? (Low: true, High: true);
                    SelectiveSafetyPlacement.AppendAtPost(
                        instances, catalog, view, botas, origin, plateId, i, physicalFaces: true, lowEnd: ends.Low, highEnd: ends.High);
                }
            }

            // Largueros: one per resolved level, at the left post's troquel X, at the level's resolved Y. A "medio
            // frente" bay is split into tramos: each LOADED tramo gets largueros of its own length (from its left
            // post), and an INTERMEDIATE post is planted at every tramo boundary. The shared end posts stay put.
            for (var i = 0; i < system.Bays.Count; i++)
            {
                var bay = system.Bays[i];
                var postPeralte = SelectivePostGeometry.PostPeralteAt(system, i);
                var troquelX = layout.TroquelXs[i]; // hook on THIS post's troquel (per-post peralte)
                var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, view);
                var tramos = SelectiveMedioFrente.Resolve(bay, troquelX, inicioX);

                if (tramos == null)
                {
                    // Normal full bay: one larguero per level spanning the whole bay.
                    AddLargueros(instances, bay.Levels, CachedBlock, view, postX[i] + troquelX, bay.BeamLength, backFace);
                    continue;
                }

                foreach (var tramo in tramos)
                {
                    if (!tramo.Loaded) continue;
                    AddLargueros(instances, bay.Levels, CachedBlock, view, postX[i] + tramo.StartOffset + troquelX, tramo.Length, backFace);
                }

                // Intermediate posts = the left post of every tramo except the first (Tramos[k].StartOffset, k>=1).
                // A level-less bay (a column) can still be split; fall back to the run height like the planta so the
                // intermediate post is never a degenerate zero-height post.
                var intermediateHeight = bay.Height > 0.0 ? bay.Height : system.Height;
                var plateEntry = catalog?.BasePlates.FindBasePlate(defaultPlateId);
                var platePeralte = plateEntry?.StandardPeralte(postPeralte) ?? 0.0;
                for (var k = 1; k < tramos.Count; k++)
                {
                    if (!presence.Intermediate(0, i, k))
                    {
                        continue; // between two empty tramos: no post
                    }

                    var origin = new Point2D(postX[i] + tramos[k].StartOffset, 0.0);
                    var plateId = AddCabeceraPost(i, ownCabecera: false, origin, intermediateHeight, postPeralte, defaultPlateId, platePeralte);

                    // I-72 A-12: the intermediate post carries its bota, as a frame post does: its own decision or the general
                    // rule of the rack, on the faces of THIS fondo that give to an aisle (SelectiveIntermediateBoots).
                    SelectiveSafetyPlacement.AppendAtIntermediatePost(instances, catalog, view, botas, origin, plateId, system, 0, i, k);
                }
            }

            SelectiveDesviadorDrawing.AppendFrontal(instances, system, catalog, view);
            AddTopes(instances, system, catalog, postX, view);
            AddTarimas(instances, system, catalog, postX, layout, view, CachedBlock);
            AddParrillas(instances, system, catalog, postX, layout, view);
            AddAnnotations(instances, system, view, postX);

            // Where each bay's larguero PROFILE cut starts (hook troquel + the ménsula overhang INICIO_PERFIL) — the
            // larguero cotas span the true cut from here, not from the troquel (which would end short by the ménsula).
            var beamStartXs = new List<double>(system.Bays.Count);
            for (var i = 0; i < system.Bays.Count; i++)
            {
                var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, system.Bays[i], view);
                beamStartXs.Add(postX[i] + layout.TroquelXs[i] + inicioX);
            }

            SelectiveDimensions.AddFrontal(instances, system, view, postX, beamStartXs);
            return instances;
        }

        /// <summary>
        /// Larguero topes in the FRONTAL (opt-in via the TopeFrontal toggle): the rear stop seen edge-on, one per
        /// larguero whose (frente,level) grid cell is on, spanning the bay (LONGITUD = larguero + ¼"), ~8" above the
        /// larguero and snapped to the TROQUEL_TOPE grid, at the left post's TROQUEL_TOPE (its X slides with the peralte).
        /// A "medio frente" bay draws a tope per LOADED tramo — its own length, at that tramo's left post — like the
        /// largueros and tarimas do (the tope must sit over the larguero it stops, not span the whole split bay).
        /// </summary>
        private static void AddTopes(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> postX, string view)
        {
            var topes = SelectiveSafetyPlacement.EnabledOfType(system, catalog, view, SelectiveSafetyPlacement.TopeType);
            if (topes.Count == 0)
            {
                return;
            }

            var tope = topes[0];
            if (!tope.Selection.TopeFrontal)
            {
                return; // the frontal is an opt-in toggle (lateral + planta always draw the tope)
            }

            // The per-frente intent (active cells, levels, loaded tramos, offsets, longitudes and each tope's source
            // larguero Y) is resolved ONCE in the family service (I-22, E6). This builder keeps only the view projection:
            // the catalogued troquel point + peralte, the rise-and-snap Y, absolute coords and the instance.
            var frontal = SelectiveTopePlan.BuildFrontal(system, catalog);
            if (frontal.Count == 0)
            {
                return;
            }

            // I-72 A-15: the point of the post and its pitch are the ones of the cabecera type, and on a CPS the tope lands by a
            // point of its own. The frontal of a fondo looks at the front post of its cabeceras, as its post geometry does, and the one
            // of its right side at the back post (I-78).
            var rules = SelectiveTopePlan.Rules(system);
            var saque = SelectiveTopePlacement.Saque(tope.Selection);
            var paso = rules.PostPitch; // single source for the troquel pitch (I-22)

            foreach (var cell in frontal)
            {
                if (cell.Frente >= postX.Count)
                {
                    continue; // beyond the drawn posts
                }

                var troquelEntry = catalog?.ConnectionLayout.FindConnectionLayout(
                    SelectiveTopePlan.AnchorPostId(system, catalog, 0, cell.Frente, atFront: !system.ViewBackFace), rules.TopePostPoint, view);
                var postParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = SelectivePostGeometry.PostPeralteAt(system, cell.Frente) };
                var troquel = SelectivePostGeometry.Resolve(troquelEntry, postParams);

                foreach (var t in cell.Topes)
                {
                    var y = SelectiveTopePlacement.SnapY(troquel.Y, t.SourceY, paso);
                    var mate = new Point2D(postX[cell.Frente] + t.StartOffset + troquel.X, y);
                    var at = SelectiveTopePlan.Insertion(system, catalog, tope.PieceId, view, mate, mirroredX: false);
                    instances.Add(SelectiveTopePlacement.Tope(
                        tope.PieceId, tope.Block, view,
                        at.X, at.Y, saque, longitud: t.Longitud, anchor: mate));
                }
            }
        }

        /// <summary>
        /// Parrillas (decks) in the FRONTAL when the element is selected and its ParrillaFrontal toggle is on: one deck
        /// per (frente, level) grid cell that is ON, seen edge-on with FRENTE = the larguero span, its origin at the
        /// bottom-left (the larguero profile start, on the load surface — exactly under the tarima). A medio-frente bay
        /// draws a deck per LOADED tramo. Role.Safety; counted in the BOM from the grid, not from these instances.
        /// </summary>
        private static void AddParrillas(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> postX, SelectivePostLayout layout, string view)
        {
            var parrillas = SelectiveSafetyPlacement.EnabledOfType(system, catalog, view, SelectiveSafetyPlacement.ParrillaType);
            if (parrillas.Count == 0)
            {
                return;
            }

            var parrilla = parrillas[0];
            if (!parrilla.Selection.ParrillaFrontal)
            {
                return; // the frontal draw is a per-view toggle
            }

            var overrideFrente = parrilla.Selection.ParrillaFrente;
            var overrideCount = parrilla.Selection.ParrillaCantidad;
            var offCells = SelectiveSafetyGrid.OffCellKeys(parrilla.Selection.ParrillaOffCells);

            // Consume the shared per-(frente, level) load-row plan (it did the medio-frente traversal once, I-22 E6);
            // project each row as a deck row at the layout X + the row's tramo offset.
            foreach (var cell in SelectiveParrillaPlan.Cells(system, catalog))
            {
                if (cell.Frente >= postX.Count || offCells.Contains((cell.Frente, cell.Level)))
                {
                    continue; // beyond the drawn posts, or this (frente, level) cell has no deck
                }

                var bay = system.Bays[cell.Frente];
                var level = bay.Levels[cell.Level];
                var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, view);
                var baseX = postX[cell.Frente] + layout.TroquelXs[cell.Frente] + inicioX;
                var surfaceY = level.Y + SelectivePostGeometry.BeamProfileStartY(catalog, BeamShown(system, level), level.BeamPeralte, view);

                foreach (var row in cell.Rows)
                {
                    PlaceParrillaRow(instances, parrilla.PieceId, parrilla.Block, view, baseX + row.StartOffset, row.Span, surfaceY, level, overrideFrente, overrideCount, row.FitToSpan);
                }
            }
        }

        /// <summary>Distribute a ROW of deck blocks over [<paramref name="anchorX"/>, +<paramref name="span"/>] at
        /// <paramref name="bottomY"/>: by default one deck per tarima (each at its bottom-left corner, exactly under the
        /// tarima), else <paramref name="overrideFrente"/>-wide decks fitting the span. FRENTE param sizes each.</summary>
        private static void PlaceParrillaRow(ICollection<HeaderBlockInstance> instances, string pieceId, string block, string view, double anchorX, double span, double bottomY, SelectiveLevel level, double overrideFrente, int overrideCount, bool fitToSpan)
        {
            var (frente, count) = ParrillaRow(span, level.PalletFrente, level.PalletCount, overrideFrente, overrideCount, fitToSpan);
            SelectiveParrillaPlacement.AppendRow(instances, pieceId, block, view, anchorX, span, bottomY, frente, count, SelectiveSafetyPlacement.ParrillaFrenteParam);
        }

        /// <summary>
        /// The (frente, count) of ONE parrilla load row over <paramref name="span"/> — the SINGLE rule the frontal draw,
        /// the BOM and the editor's live count all go through, so they agree by construction. Width: the manual
        /// <paramref name="overrideFrente"/> if positive, else the tarima's own frente. Count: the manual
        /// <paramref name="overrideCount"/> if positive, else how many decks fit (<paramref name="fitToSpan"/>, a tramo)
        /// or the level's design tarima count (a full bay) — i.e. ONE deck per tarima.
        /// A forced count is CLAMPED to what fits: the editor refuses one that doesn't, but the bay can be narrowed
        /// afterwards and drawing decks past the frame (or a negative gap) is never right.
        /// </summary>
        internal static (double frente, int count) ParrillaRow(double span, double palletFrente, int palletCount, double overrideFrente, int overrideCount, bool fitToSpan)
        {
            var frente = overrideFrente > 0.0 ? overrideFrente : palletFrente;
            if (frente <= 0.0)
            {
                return (0.0, 0); // no manual width and no tarima to copy it from
            }

            var fit = PalletFit(span, frente);
            if (overrideCount > 0)
            {
                return (frente, Math.Min(overrideCount, fit));
            }

            if (overrideFrente > 0.0)
            {
                return (frente, fit); // a manual width alone: as many as hold
            }

            return palletCount > 0 ? (frente, fitToSpan ? fit : palletCount) : (0.0, 0);
        }

        /// <summary>Text labels when the toggles are on: a number centered under each frente (bay), a number to the
        /// left of each level (of the first bay), and the rack name above the frontal.</summary>
        private static void AddAnnotations(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, string view, IReadOnlyList<double> postX)
        {
            var h = SelectiveAnnotations.TextHeightFor(system.AnnotationScale);
            var gap = h + SelectiveAnnotations.Margin;

            if (system.NumberFronts)
            {
                // Drop the frente number BELOW the cotas when they're on, so the number and the frente width measure
                // don't overlap just under the rack; without cotas it sits right under the rack.
                var reach = SelectiveDimensions.FrontalBottomReach(system);
                var numberY = reach > 0.0 ? -(reach + gap) : -gap;
                for (var i = 0; i < system.Bays.Count; i++)
                {
                    var centerX = (postX[i] + postX[i + 1]) / 2.0;
                    instances.Add(SelectiveAnnotations.Label(SelectiveAnnotations.Num(i + 1), view, new Point2D(centerX, numberY), h));
                }
            }

            if (system.NumberLevels && system.Bays.Count > 0)
            {
                var levels = system.Bays[0].Levels;
                for (var j = 0; j < levels.Count; j++)
                {
                    instances.Add(SelectiveAnnotations.Label(SelectiveAnnotations.Num(j + 1), view, new Point2D(postX[0] - gap, levels[j].Y), h));
                }
            }

            if (system.DrawRackName && !string.IsNullOrWhiteSpace(system.Name))
            {
                // I-78: the two sides of a fondo look alike, so the one of the right says so next to the name.
                var name = RackViewBaseName.DrawnSelectiveFrontal(system.Name, system.ViewBackFace ? RackFondoSide.Right : RackFondoSide.Left);
                instances.Add(SelectiveAnnotations.Label(name, view, new Point2D(postX[0], system.Height + h), h * 1.5));
            }
        }

        /// <summary>The larguero of a level this frontal shows, the one its tarimas and parrillas are seen resting on: the one of its side.</summary>
        private static string BeamShown(SelectiveRackSystem system, SelectiveLevel level) => system.ViewBackFace ? level.BackBeamOrFront : level.BeamId;

        /// <summary>
        /// Pallets (tarimas) as a VISUAL reference when DrawPallets is on: one pallet block per load position, resting on
        /// its beam's load surface (INICIO_PERFIL above the troquel) — the SAME X datum the larguero profile uses, so a
        /// pallet sits centred on the beam it rests on. Full bays use the design's per-level (and floor) pallet counts;
        /// a medio-frente bay draws pallets on each LOADED tramo, fitting as many as the tramo length allows (its tramos
        /// are free measures, not pallet-count driven). The "TARIMA" catalog block; if that row is missing in blocks.csv
        /// for this view, nothing is drawn. Never in the BOM (Role.Pallet).
        /// </summary>
        private static void AddTarimas(
            ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog,
            IReadOnlyList<double> postX, SelectivePostLayout layout, string view, Func<string, string> cachedBlock)
        {
            if (!system.DrawPallets)
            {
                return;
            }

            var palletBlock = cachedBlock(SelectiveRackDefaults.PalletPieceId);
            if (string.IsNullOrWhiteSpace(palletBlock))
            {
                return; // "TARIMA" not wired in blocks.csv for this view — nothing to draw
            }

            for (var i = 0; i < system.Bays.Count && i < postX.Count; i++)
            {
                var bay = system.Bays[i];
                var troquelX = layout.TroquelXs[i];
                var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, view);

                // The pallet rests on the larguero PROFILE, which starts at the ménsula overhang (INICIO_PERFIL X) past
                // the troquel — the same datum the larguero cotas use (beamStartXs) and the Y path uses (BeamProfileStartY).
                foreach (var row in PalletRows(bay, troquelX, inicioX))
                {
                    // ID2: left free only in the drawing. PalletRows keeps the row, because the places of pallet of the BOM (I-77) count it.
                    if (row.Level?.HidePallets ?? bay.FloorPalletHidden)
                    {
                        continue;
                    }

                    var surfaceY = row.Level == null
                        ? 0.0
                        : row.Level.Y + SelectivePostGeometry.BeamProfileStartY(catalog, BeamShown(system, row.Level), row.Level.BeamPeralte, view);
                    SelectiveTarimaPlacement.AppendRow(instances, palletBlock, view, postX[i] + row.Offset + troquelX + inicioX, row.Length, surfaceY,
                        row.Level?.PalletFrente ?? bay.FloorPalletFrente, row.Level?.PalletAlto ?? bay.FloorPalletAlto, row.Count);
                }
            }
        }

        /// <summary>One row of pallets of a bay: where its span starts past the post of the bay, its length, its level (null: the floor) and how many.</summary>
        internal readonly record struct PalletRow(double Offset, double Length, SelectiveLevel Level, int Count);

        /// <summary>
        /// The rows of pallets of one bay, which is what the rack holds there: the drawing of the pallets and the places of pallet the BOM
        /// counts (<see cref="RackCad.Application.BomItems.RackItemMetrics"/>, I-77) read the same ones.
        /// </summary>
        internal static IEnumerable<PalletRow> PalletRows(SelectiveBay bay, double troquelX, double inicioX)
        {
            if (bay.BeamLength <= 0.0)
            {
                yield break;
            }

            var tramos = SelectiveMedioFrente.Resolve(bay, troquelX, inicioX);
            if (tramos == null)
            {
                // Normal full bay: the design's counts drive the rows across the whole profile.
                if (bay.FloorPalletCount > 0 && bay.FloorPalletFrente > 0.0)
                {
                    yield return new PalletRow(0.0, bay.BeamLength, null, bay.FloorPalletCount);
                }

                foreach (var level in bay.Levels)
                {
                    if (level.CarriesLoad && level.PalletCount > 0 && level.PalletFrente > 0.0) // I-78: one larguero holds no pallet
                    {
                        yield return new PalletRow(0.0, bay.BeamLength, level, level.PalletCount);
                    }
                }

                yield break;
            }

            // Medio frente: pallets follow the largueros — one row per level per LOADED tramo, fitting as many as
            // the tramo length holds (the tramos are free measures, so the count is derived from geometry).
            foreach (var tramo in tramos)
            {
                if (!tramo.Loaded)
                {
                    continue;
                }

                var floorFit = PalletFit(tramo.Length, bay.FloorPalletFrente);
                if (bay.FloorPalletCount > 0 && floorFit > 0)
                {
                    yield return new PalletRow(tramo.StartOffset, tramo.Length, null, floorFit);
                }

                foreach (var level in bay.Levels)
                {
                    var fit = PalletFit(tramo.Length, level.PalletFrente);
                    if (level.CarriesLoad && level.PalletCount > 0 && fit > 0) // I-78: one larguero holds no pallet
                    {
                        yield return new PalletRow(tramo.StartOffset, tramo.Length, level, fit);
                    }
                }
            }
        }

        /// <summary>How many pieces of width <paramref name="frente"/> fit in <paramref name="span"/> (0 if the frente is
        /// non-positive or wider than the span). Used for medio-frente tramos and the parrilla row fit.</summary>
        internal static int PalletFit(double span, double frente)
            => frente > 0.0 && frente <= span ? (int)Math.Floor(span / frente) : 0;

        /// <summary>Adds one larguero per level at <paramref name="beamX"/> (the tramo's left-post troquel X), each
        /// stretched to <paramref name="beamLongitud"/> and to its level's peralte, sitting at the level's resolved Y.</summary>
        private static void AddLargueros(
            ICollection<HeaderBlockInstance> instances, IEnumerable<SelectiveLevel> levels,
            Func<string, string> cachedBlock, string view, double beamX, double beamLongitud, bool backFace)
        {
            foreach (var level in levels)
            {
                // I-78: a face draws only the largueros its posts carry: a level with the larguero on one side has none on the other.
                if (backFace ? !level.HasBackBeam : !level.HasFrontBeam)
                {
                    continue;
                }

                var at = new Point2D(beamX, level.Y);
                var beamId = backFace ? level.BackBeamOrFront : level.BeamId;
                var beam = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Beam,
                    PieceId = beamId,
                    BlockName = cachedBlock(beamId),
                    View = view,
                    Insertion = at,
                    ConnectionAnchor = at
                };
                beam.DynamicParameters[SelectiveRackDefaults.LengthParam] = beamLongitud;
                beam.DynamicParameters[SelectiveRackDefaults.PeralteParam] = level.BeamPeralte;
                instances.Add(beam);
            }
        }

        /// <summary>A frontal post at <paramref name="origin"/> (LONGITUD = height, PERALTE = peralte) plus its base
        /// plate (mated on the post origin) unless drawing plates is off. Shared by the run posts and a medio-frente
        /// intermediate post.</summary>
        private static void AddPostWithPlate(
            ICollection<HeaderBlockInstance> instances, RackCatalog catalog, string view, string postId, string postBlock,
            Func<string, string> cachedBlock, Point2D origin, double postHeight, double postPeralte,
            string plateId, double platePeralte, bool drawPlate)
        {
            var post = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Post,
                PieceId = postId,
                BlockName = postBlock,
                View = view,
                Insertion = origin,
                ConnectionAnchor = origin
            };
            post.DynamicParameters[SelectiveRackDefaults.LengthParam] = postHeight;
            post.DynamicParameters[SelectiveRackDefaults.PeralteParam] = postPeralte;
            instances.Add(post);

            if (!drawPlate || string.IsNullOrWhiteSpace(plateId))
            {
                return;
            }

            var plateMate = Local(catalog, plateId, SelectiveRackDefaults.PlateMatePoint, view);
            var plate = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.BasePlate,
                PieceId = plateId,
                BlockName = cachedBlock(plateId),
                View = view,
                ConnectionAnchor = origin,
                Insertion = new Point2D(origin.X - plateMate.X, origin.Y - plateMate.Y)
            };
            if (platePeralte > 0.0)
            {
                plate.DynamicParameters[SelectiveRackDefaults.PeralteParam] = platePeralte;
            }

            instances.Add(plate);
        }

        private static Point2D Local(RackCatalog catalog, string pieceId, string connectionPointId, string view)
            => CatalogLookup.Local(catalog, pieceId, connectionPointId, view);

        private static string Block(RackCatalog catalog, string pieceId, string view)
            => CatalogLookup.Block(catalog, pieceId, view);
    }
}
