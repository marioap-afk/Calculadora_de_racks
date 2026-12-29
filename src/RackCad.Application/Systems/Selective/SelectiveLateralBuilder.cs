using System;
using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Turns a resolved selective run into its LATERAL sections: one cross-section per post, positioned at the SAME X
    /// as the frontal post (<see cref="SelectivePostGeometry"/>). For a doble-profundidad rack the corte shows EVERY
    /// fondo along the depth axis (<see cref="SelectiveDepthLayout"/>): each fondo is its own cabecera at ITS OWN height
    /// (a side can be taller or shorter) with ITS OWN front/back largueros (its own levels). fondo 0's cabecera is the
    /// corte's <see cref="SelectiveCorte.Cabecera"/> (drawn by the AutoCAD side); the extra fondos + all largueros are
    /// loose instances so the corte stays a single block. Implemented safety families (protectores, topes and
    /// parrillas) are appended from their catalog blocks. Pure.
    /// </summary>
    public sealed class SelectiveLateralBuilder
    {
        /// <summary>View the lateral corte draws in (posts, celosía and largueros share it). See views.csv / blocks.csv.</summary>
        public const string LateralView = "LATERAL";

        /// <summary>Nominal vertical spacing between the doble-profundidad separadores (the dynamic uses 60"; here 100").</summary>
        public const double SeparatorMaxSpacing = 100.0;

        private readonly LateralHeaderLayoutBuilder layoutBuilder = new LateralHeaderLayoutBuilder();

        /// <summary>
        /// I-92 — THE plan a lateral corte is drawn with: its cabecera by the builder of the systems plus its largueros, grouped as every
        /// view is. The Plugin inserts exactly this plan («Insertar vista…» of the window, new and existing racks), and the equivalence of
        /// cortes (<c>RackCutSignatures</c>) compares exactly this plan, so the two cannot drift apart: what the panel calls «the same cut»
        /// is what AutoCAD would draw.
        /// </summary>
        public static HeaderRunPlan CortePlan(SelectiveCorte corte, RackCatalog catalog, string namePrefix)
        {
            if (corte == null) throw new ArgumentNullException(nameof(corte));
            return CortePlan(corte.Cabecera, corte.Largueros, catalog, namePrefix);
        }

        /// <summary>The same plan from the cabecera and the largueros of a corte (the redraw in place of a corte of the drawing uses it).</summary>
        public static HeaderRunPlan CortePlan(RackFrameConfiguration cabecera, IReadOnlyList<HeaderBlockInstance> largueros, RackCatalog catalog, string namePrefix)
        {
            var parameters = LateralHeaderParametersFactory.FromConfiguration(cabecera);
            var layout = new LateralHeaderLayoutBuilder().BuildForSystem(cabecera, parameters, catalog);
            var instances = new List<HeaderBlockInstance>(layout.Instances);
            if (largueros != null) instances.AddRange(largueros);
            return HeaderInstanceGrouper.Group(instances, namePrefix);
        }

        public IReadOnlyList<SelectiveCorte> Cortes(SelectiveRackSystem system, RackCatalog catalog)
        {
            var cortes = new List<SelectiveCorte>();
            if (system == null || system.Bays.Count == 0)
            {
                return cortes;
            }

            // Built from the catalog the caller already loaded (a field initializer would trigger its own load).
            var factory = new RackFrameConfigurationFactory(catalog);

            var grid = SelectiveDepthLayout.MasterGrid(system, catalog); // longest fondo defines the frente grid
            var postXs = grid.PostXs;
            var presence = SelectiveCabeceraPresence.Of(system, catalog, grid.TroquelXs); // I-72 A-12: which cabeceras are placed
            var offsets = SelectiveDepthLayout.Offsets(system); // one X per fondo (doble profundidad), per-fondo depth
            var template = RackFrameTemplateCatalog.FindStandardOrDefault();

            // Safety elements (lateral blocks) + the default plate whose LATERAL mate places them at the front-post base.
            // A LATERAL (end-of-row guard, LONGITUD = the corte's depth) REPLACES the botas at its frente.
            var botas = SelectiveSafetyPlacement.EnabledOfType(system, catalog, LateralView, SelectiveSafetyPlacement.BotaType);
            var laterales = SelectiveSafetyPlacement.EnabledOfType(system, catalog, LateralView, SelectiveSafetyPlacement.LateralType);
            var defaultPlateId = catalog?.Defaults?.BasePlate;

            // Each fondo has its OWN bays (own levels/heights AND its own frente count). Resolve them + a per-fondo
            // height fallback once.
            var fondoBays = new IList<SelectiveBay>[offsets.Count];
            var fondoFallback = new double[offsets.Count];
            for (var k = 0; k < offsets.Count; k++)
            {
                fondoBays[k] = SelectiveDepthLayout.BaysOfFondo(system, k);
                var m = 0.0;
                foreach (var bay in fondoBays[k]) if (bay.Height > m) m = bay.Height;
                fondoFallback[k] = m > 0.0 ? m : system.Height;
            }

            // The parrilla's EXISTENCE rule needs the troquel grid to resolve medio-frente tramos, and it is the same for
            // every corte — resolve it ONCE here (the MASTER grid, as the BOM does: every fondo's posts are a prefix of it)
            // instead of per corte, and only when a parrilla is actually selected for the lateral.
            var parrillaElements = SelectiveSafetyPlacement.EnabledOfType(system, catalog, LateralView, SelectiveSafetyPlacement.ParrillaType);
            var parrillaDeckCells = parrillaElements.Count > 0
                ? SelectiveParrillaPlan.DeckCells(system, catalog, parrillaElements[0].Selection.ParrillaFrente, parrillaElements[0].Selection.ParrillaCantidad)
                : null; // the (fondo, frente, level) cells that draw a deck, resolved once (I-22, E6)

            var topePlan = SelectiveTopePlan.Build(system, catalog); // the physical topes, resolved once; each corte projects its distinct larguero Ys

            for (var i = 0; i < postXs.Count; i++)
            {
                // A fondo with C bays has posts 0..C, so it "reaches" post i when i <= its bay count. In a corner layout
                // a shorter fondo drops out of the far cortes. I-72 A-12: of the fondos that reach the post, only those a
                // larguero reaches have their cabecera PLACED here. The FIRST placed one anchors this corte's depth (its
                // cabecera is the primary, drawn at the block origin by the AutoCAD side); the rest translate relative to
                // it, so a corte where fondo 0 has no cabecera still has a valid primary. With none placed, the post has no
                // corte: there is nothing to cut.
                var placed = new bool[offsets.Count];
                var firstReaching = -1; // the fondo whose front post is the front of this post line
                var first = -1;         // the fondo this corte is drawn from
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (i > fondoBays[k].Count)
                    {
                        continue;
                    }

                    if (firstReaching < 0) firstReaching = k;
                    placed[k] = presence.Frame(k, i);
                    if (placed[k] && first < 0) first = k;
                }

                if (first < 0)
                {
                    continue; // no cabecera on this post line
                }

                var anchorOffset = offsets[first];

                // Primary cabecera = the first placed fondo, with ITS OWN custom cabecera if that (fondo, post) has
                // one (I-43: the custom axis is per fondo, no longer fondo 0 only).
                var custom = SelectiveCabeceraAuthority.EffectiveCustomAt(system, first, i);
                RackFrameConfiguration cabecera;
                if (custom != null)
                {
                    cabecera = custom;
                }
                else
                {
                    var heightP = SelectivePostGeometry.PostHeight(fondoBays[first], i, fondoFallback[first]);
                    if (heightP <= 0.0)
                    {
                        continue;
                    }

                    cabecera = SelectiveCabeceraAuthority.BuildStandard(system, catalog, factory, template, heightP, SelectiveDepthLayout.CabeceraDepthOfFondo(system, first), i);
                }

                var extras = new List<HeaderBlockInstance>();

                // The OTHER placed fondos: each its OWN cabecera at its OWN height AND its own fondo (depth) — a side
                // can be taller/shorter and deeper/shallower — translated to its X offset relative to the anchor.
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (k == first || !placed[k])
                    {
                        continue;
                    }

                    // Each of them can carry its own custom cabecera, which overrides its height and depth whole.
                    var customK = SelectiveCabeceraAuthority.EffectiveCustomAt(system, k, i);
                    if (customK != null)
                    {
                        AddCabeceraAtOffset(extras, customK, offsets[k] - anchorOffset, catalog);
                        continue;
                    }

                    var heightK = SelectivePostGeometry.PostHeight(fondoBays[k], i, fondoFallback[k]);
                    if (heightK <= 0.0)
                    {
                        continue;
                    }

                    AddCabeceraAtOffset(extras, SelectiveCabeceraAuthority.BuildStandard(system, catalog, factory, template, heightK, SelectiveDepthLayout.CabeceraDepthOfFondo(system, k), i), offsets[k] - anchorOffset, catalog);
                }

                // Largueros: every fondo with a cabecera here contributes its OWN levels at its own X offset + depth
                // (anchor-relative).
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (!placed[k])
                    {
                        continue;
                    }

                    BuildLargueros(extras, fondoBays[k], i, SelectiveDepthLayout.CabeceraDepthOfFondo(system, k), offsets[k] - anchorOffset, catalog, presence, k);
                }

                // I-75: railing posts — the front post of fondo 0 and the back post of the last fondo rise above their cabecera.
                AddRailingPosts(extras, system, catalog, i, offsets, anchorOffset, placed, fondoBays, fondoFallback);

                // Separadores (doble profundidad): spacer beams stacked vertically every ~100" of height that span the
                // GAP between adjacent reaching fondos — same logic as the dynamic's separadores, but 100" instead of 60".
                AddSeparadores(extras, system, catalog, fondoBays, fondoFallback, anchorOffset, i, presence);

                // Larguero topes (rear pallet stops): at the central fondo's back post, one per larguero level.
                AddTopes(extras, system, catalog, topePlan, fondoBays, offsets, anchorOffset, i, placed, presence);

                // Desviadores: one physical piece on each exterior aisle face for every selected load level.
                SelectiveDesviadorDrawing.AppendLateral(extras, system, catalog, i, postXs[i], anchorOffset);

                // Tarimas (visual reference): one per reaching fondo per level, spanning the fondo along the depth axis.
                AddTarimas(extras, system, catalog, fondoBays, offsets, anchorOffset, i, placed, presence);

                // Parrillas (decks): one per reaching fondo per grid-ON level, spanning the fondo (FONDO param), seen edge-on.
                AddParrillas(extras, system, catalog, fondoBays, offsets, anchorOffset, i, parrillaDeckCells, placed, presence);

                // Botas belong to the SYSTEM, not each cabecera: ONE at the frontmost post of the post line for Left,
                // reflected to its backmost post for Right, about the center of the line's total fondo span. Never one per
                // fondo. I-72 A-12: the line runs from the front post of its frontmost fondo to the back post of its backmost
                // one whether their cabeceras are placed or not, and a bota is placed only where ITS cabecera is — it does
                // not move to another fondo. The front of the line is X=0 unless the frontmost cabecera is not placed.
                var lineFront = offsets[firstReaching] - anchorOffset;
                var lineBack = 0.0;
                var backFondo = firstReaching;
                var placedBack = 0.0; // the back post of the backmost cabecera that IS placed
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (i > fondoBays[k].Count)
                    {
                        continue;
                    }

                    var back = (offsets[k] - anchorOffset) + SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                    if (back > lineBack)
                    {
                        lineBack = back;
                        backFondo = k;
                    }

                    if (placed[k] && back > placedBack) placedBack = back;
                }

                if (SelectiveSafetyPlacement.DrawsAt(laterales, i))
                {
                    // The guard spans the cabeceras that are placed: from the one this corte is drawn from (X=0) to the backmost.
                    SelectiveSafetyPlacement.AppendAtPost(extras, catalog, LateralView, laterales, new Point2D(0.0, 0.0), defaultPlateId, i, placedBack / 2.0, longitud: placedBack);
                }
                else
                {
                    SelectiveSafetyPlacement.AppendAtPost(
                        extras, catalog, LateralView, botas, new Point2D(lineFront, 0.0), defaultPlateId, i, (lineFront + lineBack) / 2.0,
                        physicalFaces: true, lowEnd: placed[firstReaching], highEnd: placed[backFondo]);
                }

                // Annotations once, from the primary (anchor) fondo's levels + its height.
                var frontNumber = AddCorteAnnotations(extras, system, i, CollectLevels(fondoBays[first], i, presence, first), fondoBays[first], fondoFallback[first]);

                // Cotas for this corte: the anchor-relative depths (X = depth axis) of the fondos with a cabecera here, the
                // anchor fondo's larguero rows, and the corte's total height (the tallest of those fondos).
                var reachingFrontXs = new List<double>();
                var reachingDepths = new List<double>();
                var corteHeight = 0.0;
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (!placed[k])
                    {
                        continue; // this fondo has no cabecera on the corte
                    }

                    reachingFrontXs.Add(offsets[k] - anchorOffset);
                    reachingDepths.Add(SelectiveDepthLayout.CabeceraDepthOfFondo(system, k));
                    var heightK = SelectivePostGeometry.PostHeight(fondoBays[k], i, fondoFallback[k]);
                    if (heightK > corteHeight) corteHeight = heightK;
                }

                var corteLevelYs = new List<double>();
                foreach (var level in CollectLevels(fondoBays[first], i, presence, first))
                {
                    var y = Math.Round(level.Y, 4);
                    if (y > 1e-6 && !corteLevelYs.Contains(y)) corteLevelYs.Add(y);
                }
                corteLevelYs.Sort();

                SelectiveDimensions.AddLateralCorte(extras, system, LateralView, reachingFrontXs, reachingDepths, corteLevelYs, corteHeight);

                cortes.Add(new SelectiveCorte(i, postXs[i], cabecera, extras, frontNumber));
            }

            return cortes;
        }

        /// <summary>Build one fondo's cabecera geometry and translate it to its X offset (fondo 0 is drawn from its config).</summary>
        private void AddCabeceraAtOffset(ICollection<HeaderBlockInstance> result, RackFrameConfiguration cabecera, double offset, RackCatalog catalog)
        {
            if (cabecera == null || cabecera.Height <= 0.0 || cabecera.Depth <= 0.0)
            {
                return;
            }

            var parameters = LateralHeaderParametersFactory.FromConfiguration(cabecera);
            var layout = layoutBuilder.BuildForSystem(cabecera, parameters, catalog);
            foreach (var instance in layout.Instances)
            {
                result.Add(Translate(instance, offset));
            }
        }

        /// <summary>
        /// The lateral larguero sections that attach at frame <paramref name="postIndex"/> for ONE fondo (its own
        /// <paramref name="bays"/>): each distinct level of the adjacent bays gets a FRONT section at the fondo's front
        /// post (X=<paramref name="offset"/>) and a BACK section at its back post (X=offset+fondo), at the level's Y.
        /// The beam PERALTE carries over. In a lateral view the beam is seen end-on, so LONGITUD is irrelevant.
        /// </summary>
        private static void BuildLargueros(
            ICollection<HeaderBlockInstance> result, IList<SelectiveBay> bays, int postIndex, double depth, double offset, RackCatalog catalog,
            SelectiveCabeceraPresence presence, int fondo)
        {
            // I-75: the two bays a post bounds may differ only in their back larguero; each face gets one section per distinct larguero,
            // so the front one is not drawn twice where they meet.
            var fronts = new HashSet<(double, string, double)>();
            var backs = new HashSet<(double, string, double)>();
            foreach (var level in CollectLevels(bays, postIndex, presence, fondo))
            {
                var y = Math.Round(level.Y, 4);
                var peralte = Math.Round(level.BeamPeralte, 4);
                var block = catalog?.Blocks.FindBlock(level.BeamId, LateralView)?.BlockName;
                // I-75: the back section is the level's back larguero (the front one unless the cell names its own); a back larguero
                // with no lateral block is drawn with the front one's, as the planta does.
                var backId = level.BackBeamOrFront;
                var backBlock = string.Equals(backId, level.BeamId, StringComparison.OrdinalIgnoreCase)
                    ? block
                    : catalog?.Blocks.FindBlock(backId, LateralView)?.BlockName ?? block;
                // I-78: each face gets a section only where the level carries a larguero on that side.
                if (level.HasFrontBeam && fronts.Add((y, level.BeamId, peralte)))
                    result.Add(MakeLarguero(level, level.BeamId, block, x: offset, mirrored: false));          // front post of this fondo
                if (level.HasBackBeam && backs.Add((y, backId, peralte)))
                    result.Add(MakeLarguero(level, backId, backBlock, x: offset + depth, mirrored: true));    // back post of this fondo
            }
        }

        /// <summary>
        /// I-75: the railing posts of corte <paramref name="postIndex"/>. The cabecera is drawn whole at its own height (the AutoCAD
        /// side draws the primary one from its configuration alone), so a post that rises is drawn as one more piece of the SAME
        /// post profile on top of it, from the cabecera's height up by the extension: the front post of fondo 0 (X = its front) and
        /// the back post of the last fondo (mirrored, X = its back). Only where that fondo's cabecera is placed; formed only.
        /// </summary>
        private static void AddRailingPosts(
            ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, RackCatalog catalog, int postIndex,
            IReadOnlyList<double> offsets, double anchorOffset, bool[] placed, IList<SelectiveBay>[] fondoBays, double[] fondoFallback)
        {
            if (!HeaderConstructionRules.For(system.HeaderConstruction).HasRailingPosts || offsets.Count == 0)
            {
                return;
            }

            var front = SelectivePostGeometry.PostExtensionAt(system, postIndex, back: false);
            if (front > 0.0 && placed[0])
            {
                var custom = SelectiveCabeceraAuthority.EffectiveCustomAt(system, 0, postIndex);
                var height = custom?.Height ?? SelectivePostGeometry.PostHeight(fondoBays[0], postIndex, fondoFallback[0]);
                var postId = FirstNonBlank(custom?.LeftPost?.PostCatalogId, system.PostId);
                result.Add(RailingPost(catalog, postId, new Point2D(offsets[0] - anchorOffset, height), front, mirrored: false));
            }

            var last = offsets.Count - 1;
            var back = SelectivePostGeometry.PostExtensionAt(system, postIndex, back: true);
            if (back > 0.0 && placed[last])
            {
                var custom = SelectiveCabeceraAuthority.EffectiveCustomAt(system, last, postIndex);
                var height = custom?.Height ?? SelectivePostGeometry.PostHeight(fondoBays[last], postIndex, fondoFallback[last]);
                var postId = FirstNonBlank(custom?.RightPost?.PostCatalogId, custom?.LeftPost?.PostCatalogId, system.PostId);
                var x = offsets[last] - anchorOffset + SelectiveDepthLayout.CabeceraDepthOfFondo(system, last);
                result.Add(RailingPost(catalog, postId, new Point2D(x, height), back, mirrored: true));
            }
        }

        private static HeaderBlockInstance RailingPost(RackCatalog catalog, string postId, Point2D at, double length, bool mirrored)
        {
            var post = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Post,
                PieceId = postId,
                BlockName = catalog?.Blocks.FindBlock(postId, LateralView)?.BlockName,
                View = LateralView,
                MirroredX = mirrored,
                Insertion = at,
                ConnectionAnchor = at
            };
            post.DynamicParameters[SelectiveRackDefaults.LengthParam] = length;
            return post;
        }

        private static string FirstNonBlank(params string[] values)
        {
            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
            }

            return null;
        }

        /// <summary>
        /// Separadores between adjacent REACHING fondos (doble profundidad) for this corte: spacer beams stacked
        /// vertically (one per ~<see cref="SeparatorMaxSpacing"/>" of height, the dynamic's distribution) that span the
        /// GAP between fondo k's back post and fondo k+1's front post. Each beam is the <c>SEPARADOR</c> block (FRONTAL,
        /// like the dynamic), anchored on the back post's <c>TROQUEL_SEPARADOR</c>, with LONGITUD = the gap. Loose.
        /// </summary>
        private void AddSeparadores(
            ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, RackCatalog catalog,
            IList<SelectiveBay>[] fondoBays, double[] fondoFallback, double anchorOffset, int postIndex,
            SelectiveCabeceraPresence presence)
        {
            // Reaching fondos, adjacent pairs and gaps: the shared physical topology, resolved once (I-22, E6). The
            // lateral projects each gap as a vertical stack of separadors at this corte.
            var gaps = SelectiveSeparadorPlan.GapsAt(system, postIndex, presence);
            if (gaps.Count == 0)
            {
                return;
            }

            var separatorBlock = CatalogLookup.Block(catalog, DynamicRackDefaults.SeparatorCatalogId, DynamicRackDefaults.SeparatorView);
            var separatorMate = CatalogLookup.Local(catalog, DynamicRackDefaults.SeparatorCatalogId, DynamicRackDefaults.SeparatorMatePoint, DynamicRackDefaults.SeparatorView);
            var troquelSeparador = CatalogLookup.Local(catalog, system.PostId, DynamicRackDefaults.SeparatorPostPoint, LateralView);
            const double paso = SelectiveRackDefaults.TroquelPaso; // the standard troquel pitch (single source, I-22)

            foreach (var gap in gaps)
            {
                var structural = SelectiveCabeceraAuthority.SeparatorAt(system, catalog, gap, postIndex);
                if (structural != null)
                {
                    var firstHeight = SelectiveCabeceraAuthority.UsableCustomAt(system, gap.FrontFondo, postIndex)?.Height
                        ?? SelectivePostGeometry.PostHeight(fondoBays[gap.FrontFondo], postIndex, fondoFallback[gap.FrontFondo]);
                    var secondHeight = SelectiveCabeceraAuthority.UsableCustomAt(system, gap.BackFondo, postIndex)?.Height
                        ?? SelectivePostGeometry.PostHeight(fondoBays[gap.BackFondo], postIndex, fondoFallback[gap.BackFondo]);
                    foreach (var level in structural.Levels(Math.Min(firstHeight, secondHeight), maxSpacing: SeparatorMaxSpacing))
                    {
                        result.Add(structural.InLateral(gap.BackOffset - anchorOffset, level, gap.Length));
                    }
                    continue;
                }

                if (string.IsNullOrWhiteSpace(separatorBlock) || string.IsNullOrWhiteSpace(system.PostId))
                {
                    continue;
                }

                // Tie up to where BOTH fondos exist (the shorter one).
                var height = Math.Min(
                    SelectivePostGeometry.PostHeight(fondoBays[gap.FrontFondo], postIndex, fondoFallback[gap.FrontFondo]),
                    SelectivePostGeometry.PostHeight(fondoBays[gap.BackFondo], postIndex, fondoFallback[gap.BackFondo]));
                if (height <= 0.0)
                {
                    continue;
                }

                var backX = gap.BackOffset - anchorOffset; // fondo k's back post, anchor-relative
                var levels = SeparatorLevelCalculator.Levels(height, troquelSeparador.Y, paso, maxSpacing: SeparatorMaxSpacing);
                foreach (var level in levels)
                {
                    // Anchor on the (mirrored) back post's TROQUEL_SEPARADOR, one troquel inside the post; span the gap.
                    var anchor = new Point2D(backX - troquelSeparador.X, level);
                    result.Add(SelectiveSeparadorPlacement.Separador(separatorBlock, DynamicRackDefaults.SeparatorView, anchor, separatorMate, gap.Length));
                }
            }
        }

        /// <summary>
        /// Larguero topes (rear pallet stops) for this corte: at the back post of each tope fondo (central shared, or
        /// the central pair per-fondo), one per larguero level whose (frente,level) grid cell is on, ~8" above the
        /// larguero, mated on the (mirrored) back post's <c>TROQUEL_SEPARADOR</c>, SAQUE from the config. Loose; the
        /// levels of the two bays a corte bounds are deduped by Y so the same height isn't drawn twice.
        /// </summary>
        private void AddTopes(
            ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, RackCatalog catalog,
            IReadOnlyList<SelectiveTopePlan.SpotTopes> topePlan, IList<SelectiveBay>[] fondoBays, IReadOnlyList<double> offsets, double anchorOffset, int postIndex,
            bool[] placed, SelectiveCabeceraPresence presence)
        {
            if (topePlan.Count == 0)
            {
                return;
            }

            // EnabledOfType provides the drawable check + the LATERAL block + saque; the geometry comes from the plan.
            var topes = SelectiveSafetyPlacement.EnabledOfType(system, catalog, LateralView, SelectiveSafetyPlacement.TopeType);
            if (topes.Count == 0 || string.IsNullOrWhiteSpace(system.PostId))
            {
                return;
            }

            var tope = topes[0];
            var saque = SelectiveTopePlacement.Saque(tope.Selection);
            // I-72 A-15: the point of the post and its pitch are the ones of the cabecera type —TROQUEL_TOPE every 2 in on the formed
            // post, TROQUEL every 4 in on a CPS— and on a CPS the tope lands by a point of its own (SelectiveTopePlan.Insertion).
            var rules = SelectiveTopePlan.Rules(system);
            var paso = rules.PostPitch; // the tope must land on a tope troquel: mate.Y + a whole number of pasos (single source, I-22)

            foreach (var spot in topePlan)
            {
                var f = spot.Fondo;
                if (f < 0 || f >= fondoBays.Length || !placed[f])
                {
                    continue; // fondo f has no cabecera on this corte (it does not reach it, or no larguero reaches it there)
                }

                // Both spots of a per-fondo pair flank the CENTRAL GAP: fondo c's back post, and fondo c+1's FRONT post.
                var frontX = offsets[f] - anchorOffset;
                var postX = spot.AtFront ? frontX : frontX + SelectiveDepthLayout.CabeceraDepthOfFondo(system, f);
                var troquel = CatalogLookup.Local(
                    catalog, SelectiveTopePlan.AnchorPostId(system, catalog, f, postIndex, spot.AtFront), rules.TopePostPoint, LateralView);
                var mateX = spot.AtFront ? postX + troquel.X : postX - troquel.X; // the troquel of the tope, facing the gap

                // Grid-filtered distinct larguero heights of the (up to two) bays this corte bounds (from the plan).
                var ys = new HashSet<double>();
                foreach (var cell in spot.Cells)
                {
                    if (cell.Frente != postIndex - 1 && cell.Frente != postIndex) continue;
                    if (!presence.FrontArrives(f, cell.Frente, postIndex)) continue; // its tramo next to this post is empty (decisions §35)
                    foreach (var y in cell.LargueroYs) ys.Add(Math.Round(y, 4));
                }

                foreach (var y0 in ys)
                {
                    // Rise ~8" above the larguero, then snap to the TROQUEL_TOPE grid (a whole number of pasos from the mate).
                    var y = SelectiveTopePlacement.SnapY(troquel.Y, y0, paso);
                    var mate = new Point2D(mateX, y);
                    var at = SelectiveTopePlan.Insertion(system, catalog, tope.PieceId, LateralView, mate, spot.Mirror);
                    result.Add(SelectiveTopePlacement.Tope(tope.PieceId, tope.Block, LateralView, at.X, at.Y, saque, mirroredX: spot.Mirror, anchor: mate));
                }
            }
        }

        /// <summary>
        /// Tarimas (pallet visual reference) for this corte when DrawPallets is on: one pallet per REACHING fondo per
        /// level, seen edge-on so it spans the fondo along the DEPTH axis (its LONGITUD param carries the fondo, its
        /// ALTURA the pallet alto). All the pallets of a level across the frente overlap into one in the lateral
        /// projection, so a single pallet per fondo/level is drawn. Centred on the cabecera depth, resting on the same
        /// load surface (INICIO_PERFIL Y) the frontal uses. Plus the floor pallet, if the fondo has one. Never in the BOM.
        /// The "TARIMA_GENERICA" catalog block for the LATERAL view; if that row is missing, nothing is drawn.
        /// </summary>
        private static void AddTarimas(
            ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, RackCatalog catalog,
            IList<SelectiveBay>[] fondoBays, IReadOnlyList<double> offsets, double anchorOffset, int postIndex, bool[] placed,
            SelectiveCabeceraPresence presence)
        {
            if (!system.DrawPallets)
            {
                return;
            }

            var block = catalog?.Blocks.FindBlock(SelectiveRackDefaults.PalletPieceId, LateralView)?.BlockName;
            if (string.IsNullOrWhiteSpace(block))
            {
                return; // "TARIMA_GENERICA" not wired for the LATERAL view — nothing to draw
            }

            for (var k = 0; k < offsets.Count; k++)
            {
                if (!placed[k])
                {
                    continue; // this fondo has no cabecera on this corte
                }

                var palletFondo = SelectiveDepthLayout.DepthOfFondo(system, k); // the pallet's depth = LONGITUD in lateral
                if (palletFondo <= 0.0)
                {
                    continue;
                }

                // Centre the pallet on the cabecera span (front post at offsetRel, back post at +cabeceraDepth); a pallet
                // deeper than the frame overhangs the beams front and back, as real pallets do.
                var offsetRel = offsets[k] - anchorOffset;
                var startX = offsetRel + (SelectiveDepthLayout.CabeceraDepthOfFondo(system, k) - palletFondo) / 2.0;

                // Dedup by Y ALONE: CollectLevels keeps distinct beams at the same height (each larguero needs its own
                // end-section), but a tarima is one visual reference per load height — two beams at one Y = one pallet.
                var seenY = new HashSet<double>();
                foreach (var level in CollectLevels(fondoBays[k], postIndex, presence, k, drawnPalletsOnly: true))
                {
                    // I-78: a level with the larguero on one side holds no pallet (and does not hide the one of a neighbour at its height).
                    if (!level.CarriesLoad || level.PalletAlto <= 0.0 || !seenY.Add(Math.Round(level.Y, 4)))
                    {
                        continue;
                    }

                    // Height (INICIO_PERFIL Y above the troquel) is view-independent, so reuse the frontal load surface.
                    var surfaceY = level.Y + SelectivePostGeometry.BeamProfileStartY(catalog, level.BeamId, level.BeamPeralte, SelectiveRackDefaults.View);
                    result.Add(SelectiveTarimaPlacement.Pallet(block, LateralView,startX, surfaceY, palletFondo, level.PalletAlto));
                }

                var floorAlto = FloorPalletAltoOf(fondoBays[k], postIndex, presence, k);
                if (floorAlto > 0.0)
                {
                    result.Add(SelectiveTarimaPlacement.Pallet(block, LateralView,startX, 0.0, palletFondo, floorAlto)); // the ground pallet rests on the floor
                }
            }
        }

        /// <summary>The floor pallet ALTURA of the (up to two) bays post <paramref name="postIndex"/> bounds — the ground
        /// pallet that rests on the floor with no larguero — or 0 if neither has one. A bay whose tramo next to the post is
        /// empty has no pallet there (decisions §35).</summary>
        private static double FloorPalletAltoOf(IList<SelectiveBay> bays, int postIndex, SelectiveCabeceraPresence presence, int fondo)
        {
            for (var b = postIndex - 1; b <= postIndex; b++)
            {
                if (b < 0 || b >= bays.Count || !presence.FrontArrives(fondo, b, postIndex))
                {
                    continue;
                }

                if (bays[b].FloorPalletCount > 0 && bays[b].FloorPalletAlto > 0.0 && !bays[b].FloorPalletHidden) // ID2
                {
                    return bays[b].FloorPalletAlto;
                }
            }

            return 0.0;
        }

        /// <summary>
        /// Parrillas (decks) in the LATERAL when the element is selected and its ParrillaLateral toggle is on: one deck
        /// per REACHING fondo per distinct level whose (frente,level) grid cell is ON (checked across the two bays the
        /// corte bounds, like the topes), seen edge-on with FONDO = the cabecera depth. Origin bottom-left = the fondo's
        /// FRONT post, on the load surface. Role.Safety; the BOM counts the grid, not these instances.
        /// </summary>
        private static void AddParrillas(
            ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, RackCatalog catalog,
            IList<SelectiveBay>[] fondoBays, IReadOnlyList<double> offsets, double anchorOffset, int postIndex,
            HashSet<(int, int, int)> parrillaDeckCells, bool[] placed, SelectiveCabeceraPresence presence)
        {
            var parrillas = SelectiveSafetyPlacement.EnabledOfType(system, catalog, LateralView, SelectiveSafetyPlacement.ParrillaType);
            if (parrillas.Count == 0)
            {
                return;
            }

            var parrilla = parrillas[0];
            if (!parrilla.Selection.ParrillaLateral)
            {
                return; // the lateral draw is a per-view toggle
            }

            var offCells = SelectiveSafetyGrid.OffCellKeys(parrilla.Selection.ParrillaOffCells);

            for (var k = 0; k < offsets.Count; k++)
            {
                if (!placed[k])
                {
                    continue; // this fondo has no cabecera on this corte
                }

                var fondo = SelectiveDepthLayout.CabeceraDepthOfFondo(system, k); // the deck spans post-to-post
                if (fondo <= 0.0)
                {
                    continue;
                }

                var offsetRel = offsets[k] - anchorOffset; // the deck's front (left) edge
                var bays = fondoBays[k];
                var seenY = new HashSet<double>();
                for (var b = postIndex - 1; b <= postIndex; b++)
                {
                    if (b < 0 || b >= bays.Count || !presence.FrontArrives(k, b, postIndex))
                    {
                        continue; // not a bay of this fondo, or its tramo next to this post is empty (decisions §35)
                    }

                    for (var lvl = 0; lvl < bays[b].Levels.Count; lvl++)
                    {
                        if (offCells.Contains((b, lvl)))
                        {
                            continue; // this (frente, level) cell has no deck
                        }

                        var level = bays[b].Levels[lvl];

                        // The plan already resolved which cells draw a deck (grid ON + at least one fits); a level the
                        // frontal and BOM leave empty stays empty end-on too, so zero decks stays zero (I-22, E6).
                        if (parrillaDeckCells == null || !parrillaDeckCells.Contains((k, b, lvl)))
                        {
                            continue;
                        }

                        if (!seenY.Add(Math.Round(level.Y, 4)))
                        {
                            continue; // the level stack collapses to one deck per height in the lateral
                        }

                        var surfaceY = level.Y + SelectivePostGeometry.BeamProfileStartY(catalog, level.BeamId, level.BeamPeralte, SelectiveRackDefaults.View);
                        result.Add(SelectiveParrillaPlacement.Deck(parrilla.PieceId, parrilla.Block, LateralView, offsetRel, surfaceY, SelectiveSafetyPlacement.ParrillaFondoParam, fondo));
                    }
                }
            }
        }

        /// <summary>The distinct levels attaching at post <paramref name="postIndex"/> from the (up to two) bays it
        /// bounds, deduped by (Y, beam, peralte) — NOT by Y alone: adjacent bays can carry DIFFERENT beams at the same
        /// height, and each distinct one deserves its lateral section. A bay attaches at the post only when a larguero of
        /// it reaches the post: a «medio frente» whose tramo next to the post is empty gives none of its levels to this
        /// corte, as the frontal draws none of them there (<see cref="SelectiveCabeceraPresence.FrontArrives"/>;
        /// decisions §35). ID2: with <paramref name="drawnPalletsOnly"/>, a level whose pallets are not drawn is left out before the
        /// dedup, so it does not hide the pallet of the neighbour at its height.</summary>
        private static IReadOnlyList<SelectiveLevel> CollectLevels(
            IList<SelectiveBay> bays, int postIndex, SelectiveCabeceraPresence presence, int fondo, bool drawnPalletsOnly = false)
        {
            var byKey = new Dictionary<(double Y, string BeamId, string BackBeamId, double Peralte, SelectiveBeamSides Sides), SelectiveLevel>();
            void Collect(int bayIndex)
            {
                if (bayIndex < 0 || bayIndex >= bays.Count || !presence.FrontArrives(fondo, bayIndex, postIndex))
                {
                    return;
                }

                foreach (var level in bays[bayIndex].Levels)
                {
                    if (drawnPalletsOnly && level.HidePallets)
                    {
                        continue;
                    }

                    // I-78: and by its sides, so a neighbour with the larguero on the other side still gives its section.
                    var key = (Math.Round(level.Y, 4), level.BeamId, level.BackBeamOrFront, Math.Round(level.BeamPeralte, 4), level.BeamSides);
                    if (!byKey.ContainsKey(key))
                    {
                        byKey[key] = level;
                    }
                }
            }

            Collect(postIndex - 1);
            Collect(postIndex);
            return new List<SelectiveLevel>(byKey.Values);
        }

        /// <summary>Clone an instance shifted by <paramref name="dx"/> along X — used to repeat a cabecera at each extra fondo.</summary>
        private static HeaderBlockInstance Translate(HeaderBlockInstance source, double dx)
        {
            var clone = new HeaderBlockInstance
            {
                Role = source.Role,
                PieceId = source.PieceId,
                BlockName = source.BlockName,
                View = source.View,
                RotationRadians = source.RotationRadians,
                MirroredX = source.MirroredX,
                Text = source.Text,
                TextHeight = source.TextHeight,
                ConnectionAnchor = new Point2D(source.ConnectionAnchor.X + dx, source.ConnectionAnchor.Y),
                Insertion = new Point2D(source.Insertion.X + dx, source.Insertion.Y)
            };

            foreach (var pair in source.DynamicParameters)
            {
                clone.DynamicParameters[pair.Key] = pair.Value;
            }

            return clone;
        }

        /// <summary>Lateral-corte text labels (when the toggles are on): a number per level on the left, the post
        /// (frente) number and the rack name at the top of the corte. Returns the label of the post number it drew, or null
        /// (I-92 D-1: the one text the comparison of equivalent cortes leaves out).</summary>
        private static HeaderBlockInstance AddCorteAnnotations(ICollection<HeaderBlockInstance> result, SelectiveRackSystem system, int postIndex, IEnumerable<SelectiveLevel> levels, IList<SelectiveBay> primaryBays, double primaryFallback)
        {
            var h = SelectiveAnnotations.TextHeightFor(system.AnnotationScale);
            var gap = h + SelectiveAnnotations.Margin;

            if (system.NumberLevels)
            {
                var ys = new List<double>();
                foreach (var level in levels)
                {
                    var y = Math.Round(level.Y, 4);
                    if (!ys.Contains(y)) ys.Add(y);
                }
                ys.Sort();

                for (var j = 0; j < ys.Count; j++)
                {
                    result.Add(SelectiveAnnotations.Label(SelectiveAnnotations.Num(j + 1), LateralView, new Point2D(-gap, ys[j]), h));
                }
            }

            var height = SelectivePostGeometry.PostHeight(primaryBays, postIndex, primaryFallback);

            HeaderBlockInstance frontNumber = null;
            if (system.NumberFronts)
            {
                frontNumber = SelectiveAnnotations.Label(SelectiveAnnotations.Num(postIndex + 1), LateralView, new Point2D(0.0, height + gap), h);
                result.Add(frontNumber);
            }

            if (system.DrawRackName && !string.IsNullOrWhiteSpace(system.Name))
            {
                result.Add(SelectiveAnnotations.Label(system.Name.Trim(), LateralView, new Point2D(0.0, height + gap + h * 2.0), h * 1.5));
            }

            return frontNumber;
        }

        private static HeaderBlockInstance MakeLarguero(SelectiveLevel level, string beamId, string block, double x, bool mirrored)
        {
            var at = new Point2D(x, level.Y);
            var beam = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Beam,
                PieceId = beamId,
                BlockName = block,
                View = LateralView,
                MirroredX = mirrored,
                Insertion = at,
                ConnectionAnchor = at
            };
            beam.DynamicParameters[SelectiveRackDefaults.PeralteParam] = level.BeamPeralte;
            return beam;
        }
    }

    /// <summary>One lateral cross-section of a selective run: the cabecera (frame) at post <see cref="PostIndex"/>, its
    /// X, and the larguero sections that attach there (front + back per level).</summary>
    public sealed class SelectiveCorte
    {
        public SelectiveCorte(int postIndex, double x, RackFrameConfiguration cabecera, IReadOnlyList<HeaderBlockInstance> largueros, HeaderBlockInstance frontNumber = null)
        {
            PostIndex = postIndex;
            X = x;
            Cabecera = cabecera;
            Largueros = largueros ?? new List<HeaderBlockInstance>();
            FrontNumber = frontNumber;
        }

        public int PostIndex { get; }
        public double X { get; }
        public RackFrameConfiguration Cabecera { get; }

        /// <summary>The lateral larguero sections that attach at this frame (front at X=0, back at X=fondo, per level).</summary>
        public IReadOnlyList<HeaderBlockInstance> Largueros { get; }

        /// <summary>
        /// I-92 D-1: the label of this corte's own post number («Numerar frentes»), the very instance inside <see cref="Largueros"/>,
        /// or null when the option is off. It is drawn as it is; only the comparison of equivalent cortes leaves its text out.
        /// </summary>
        public HeaderBlockInstance FrontNumber { get; }
    }
}
