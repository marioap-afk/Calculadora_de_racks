using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Builds the PLANTA (top-down) view of a whole selective run. Orientation (per the catalog's PLANTA points):
    /// <b>X = fondo</b> (each frame's cabecera spans X: front post at 0, back at fondo) and <b>Y = frente</b> (the
    /// largueros run along Y, LONGITUD = the beam length). One cabecera-planta per post is stacked at its frente
    /// position (<see cref="SelectivePostGeometry"/>'s post Xs, read here as Ys), and per bay a FRONT + BACK
    /// larguero connects consecutive frames along Y. <see cref="BuildPlan"/> groups identical frames into shared
    /// nested definitions (the ARRAY pattern the dynamic lateral uses) so a long run draws each distinct frame
    /// once; <see cref="Build"/> flattens that plan into loose instances. Pure — no AutoCAD.
    /// </summary>
    public sealed class SelectivePlantaBuilder
    {
        private const string PlantaView = "PLANTA";

        private readonly PlantaHeaderLayoutBuilder frameBuilder = new PlantaHeaderLayoutBuilder();

        /// <summary>
        /// The planta as a structured plan: each distinct cabecera-planta frame is one <see cref="HeaderGroup"/>
        /// (its pieces built ONCE at Y=0) placed at every frente Y where it repeats; largueros and annotations
        /// stay loose. Standard posts share a group when their resolved height/peralte/fondo match; a post with a
        /// custom cabecera always gets its OWN group (edits may diverge it from its twins later).
        /// </summary>
        public HeaderRunPlan BuildPlan(SelectiveRackSystem system, RackCatalog catalog)
        {
            var loose = new List<HeaderBlockInstance>();
            if (system == null || system.Bays.Count == 0)
            {
                return new HeaderRunPlan(new List<HeaderGroup>(), loose);
            }

            // Built from the catalog the caller already loaded (a field initializer would trigger its own load).
            var factory = new RackFrameConfigurationFactory(catalog);

            var layout = SelectiveDepthLayout.MasterGrid(system, catalog); // longest fondo defines the frente grid
            var frenteYs = layout.PostXs; // master frente positions, read as Y here
            var offsets = SelectiveDepthLayout.Offsets(system); // one X per fondo (doble profundidad), per-fondo depth
            var template = RackFrameTemplateCatalog.FindStandardOrDefault();

            // I-72 A-12: a cabecera no larguero of its fondo reaches is not placed. ONE authority says which.
            var presence = SelectiveCabeceraPresence.Of(system, catalog, layout.TroquelXs);

            var groups = new List<PlantaGroupBuilder>();
            var shared = new Dictionary<string, PlantaGroupBuilder>(StringComparer.Ordinal);
            var customGroups = new Dictionary<RackFrameConfiguration, PlantaGroupBuilder>(ReferenceEqualityComparer.Instance);

            // Safety elements (planta blocks) + the default plate whose PLANTA mate places them at the front-post base.
            // Loose (not grouped): a per-post side may differ, and the frames stay shared for the ARRAY pattern. A LATERAL
            // (end-of-row guard, LONGITUD = the frente's depth span) REPLACES the botas at its frente.
            var botas = SelectiveSafetyPlacement.EnabledOfType(system, catalog, PlantaView, SelectiveSafetyPlacement.BotaType);
            var laterales = SelectiveSafetyPlacement.EnabledOfType(system, catalog, PlantaView, SelectiveSafetyPlacement.LateralType);
            var defaultPlateId = catalog?.Defaults?.BasePlate;

            // Each fondo's own height fallback (a fondo with only level-less bays still needs a post height).
            var fondoFallbacks = new double[offsets.Count];
            for (var k = 0; k < offsets.Count; k++)
            {
                fondoFallbacks[k] = FondoHeightFallback(SelectiveDepthLayout.BaysOfFondo(system, k), system.Height);
            }

            // One cabecera-planta per (frame, fondo), stacked at its frente Y (fondo runs along X). Each fondo can have
            // its OWN depth AND its OWN frente count (a corner layout): a shorter fondo places fewer frames — its posts
            // are a prefix of the master grid, so it just stops early. Height/peralte are per fondo too.
            for (var i = 0; i < frenteYs.Count; i++)
            {
                var framePeralte = SelectivePostGeometry.PostPeralteAt(system, i);

                // Botas belong to the SYSTEM, not each cabecera: "Izquierda/Derecha/Ambos" is the FRONT vs BACK aisle
                // of the whole depth. So one bota goes at the system's frontmost post and its mirror at the backmost —
                // never one per fondo. Span THIS frente over the fondos that REACH it (a corner layout drops deeper
                // fondos at far frentes); the frontmost front post and the backmost back post bound it, center between.
                var frenteFront = double.MaxValue;
                var frenteBack = 0.0;
                var frontFondo = -1; // the fondo whose front post is the front of this line, and the one whose back post is its back
                var backFondo = -1;
                var placedFront = double.MaxValue; // the same span over the cabeceras that ARE placed on this line (I-72 A-12)
                var placedBack = 0.0;
                for (var k = 0; k < offsets.Count; k++)
                {
                    if (i >= SelectiveDepthLayout.BaysOfFondo(system, k).Count + 1) continue; // fondo k doesn't reach this frente
                    var back = offsets[k] + SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                    if (offsets[k] < frenteFront)
                    {
                        frenteFront = offsets[k];
                        frontFondo = k;
                    }

                    if (back > frenteBack)
                    {
                        frenteBack = back;
                        backFondo = k;
                    }

                    if (!presence.Frame(k, i)) continue;
                    if (offsets[k] < placedFront) placedFront = offsets[k];
                    if (back > placedBack) placedBack = back;
                }

                if (frenteFront <= frenteBack)
                {
                    // One element at the system front post (Left), reflected to the system back (Right) about the center.
                    // A LATERAL at this frente replaces the botas and spans the frente's depth (LONGITUD).
                    var frenteCenterX = (frenteFront + frenteBack) / 2.0;
                    var at = new Point2D(frenteFront, frenteYs[i]);
                    if (SelectiveSafetyPlacement.DrawsAt(laterales, i))
                    {
                        // The lateral block already spans the fondo; it stays at the front post and only its GUIDE flips
                        // side (a Y-flip in place), not the bota's X-reflection to the back. I-72 A-12: it spans the cabeceras
                        // that are placed on this line, from the frontmost to the backmost; with none there is no guard.
                        if (placedFront <= placedBack)
                        {
                            SelectiveSafetyPlacement.AppendAtPost(loose, catalog, PlantaView, laterales, new Point2D(placedFront, frenteYs[i]), defaultPlateId, i, longitud: placedBack - placedFront, mirrorYInPlace: true);
                        }
                    }
                    else
                    {
                        // I-72 A-12: each bota stands on a cabecera — the front one on the frontmost fondo of the line, the back
                        // one on the backmost. Where that cabecera is not placed, neither is its bota: it does not move to
                        // another fondo.
                        SelectiveSafetyPlacement.AppendAtPost(
                            loose, catalog, PlantaView, botas, at, defaultPlateId, i, frenteCenterX,
                            physicalFaces: true, lowEnd: presence.Frame(frontFondo, i), highEnd: presence.Frame(backFondo, i));
                    }
                }

                for (var k = 0; k < offsets.Count; k++)
                {
                    var baysK = SelectiveDepthLayout.BaysOfFondo(system, k);
                    if (i >= baysK.Count + 1)
                    {
                        continue; // fondo k doesn't reach this frente post (it has fewer frentes)
                    }

                    if (!presence.Frame(k, i))
                    {
                        continue; // I-72 A-12: no larguero of fondo k reaches this frame
                    }

                    var depthK = SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                    var height = SelectivePostGeometry.PostHeight(baysK, i, fondoFallbacks[k]);
                    var resolvedHeight = height > 0.0 ? height : system.Height;

                    // The custom cabecera of THIS (fondo, post) — I-43: every fondo can carry its own.
                    var custom = SelectiveCabeceraAuthority.EffectiveCustomAt(system, k, i);

                    PlantaGroupBuilder group;
                    if (custom != null)
                    {
                        // Custom cabecera: never shared, even with an identical twin — editing one must not move both. I-75: the posts
                        // that follow the «cabecera tipo» carry ONE instance per depth and peralte (the resolver's), so they are one group:
                        // the type is edited once for all of them.
                        if (!customGroups.TryGetValue(custom, out group))
                        {
                            group = NewGroup(groups, custom, catalog, framePeralte, system.DrawBasePlate);
                            customGroups[custom] = group;
                        }
                    }
                    else
                    {
                        var key = GroupKey(resolvedHeight, framePeralte, depthK);
                        if (!shared.TryGetValue(key, out group))
                        {
                            var cabecera = SelectiveCabeceraAuthority.BuildStandard(system, catalog, factory, template, resolvedHeight, depthK, i);
                            group = NewGroup(groups, cabecera, catalog, framePeralte, system.DrawBasePlate);
                            shared[key] = group;
                        }
                    }

                    group.Placements.Add(new HeaderPlacement(offsets[k], mirrored: false, insertionY: frenteYs[i]));
                }
            }

            // Medio frente: an intermediate cabecera-planta at EVERY tramo boundary (per fondo) — like the frontal's
            // intermediate posts but along Y. Reuses the frame groups (same footprint).
            for (var k = 0; k < offsets.Count; k++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                var depthK = SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                for (var i = 0; i < bays.Count && i < frenteYs.Count; i++)
                {
                    var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bays[i], SelectiveRackDefaults.View);
                    var tramos = SelectiveMedioFrente.Resolve(bays[i], layout.TroquelXs[i], inicioX);
                    if (tramos == null)
                    {
                        continue; // not split (or the tramos don't fit) → no intermediate cabecera
                    }

                    var framePeralte = SelectivePostGeometry.PostPeralteAt(system, i);
                    var h = bays[i].Height > 0.0 ? bays[i].Height : system.Height;
                    var key = GroupKey(h, framePeralte, depthK);
                    PlantaGroupBuilder group = null;

                    // One intermediate cabecera per tramo boundary = the left post of every tramo except the first. I-72 A-12:
                    // not between two empty tramos. Its group is built at the first one that is placed.
                    for (var t = 1; t < tramos.Count; t++)
                    {
                        if (!presence.Intermediate(k, i, t))
                        {
                            continue;
                        }

                        if (group == null && !shared.TryGetValue(key, out group))
                        {
                            var cabecera = SelectiveCabeceraAuthority.BuildStandard(system, catalog, factory, template, h, depthK, i);
                            group = NewGroup(groups, cabecera, catalog, framePeralte, system.DrawBasePlate);
                            shared[key] = group;
                        }

                        group.Placements.Add(new HeaderPlacement(offsets[k], mirrored: false, insertionY: frenteYs[i] + tramos[t].StartOffset));

                        // I-72 A-12: and its botas, on the faces of this fondo that give to an aisle — the near one at the front
                        // post of this cabecera, the far one reflected to its back post. The BOM counts them from here.
                        SelectiveSafetyPlacement.AppendAtIntermediatePost(
                            loose, catalog, PlantaView, botas, new Point2D(offsets[k], frenteYs[i] + tramos[t].StartOffset), defaultPlateId,
                            system, k, i, t, mirrorAxisX: offsets[k] + depthK / 2.0);
                    }
                }
            }

            AddLargueros(loose, system, catalog, frenteYs, offsets, layout.TroquelXs);
            AddSeparadores(loose, system, catalog, frenteYs, offsets, presence);
            AddTopes(loose, system, catalog, frenteYs, offsets);
            SelectiveDesviadorDrawing.AppendPlanta(loose, system, catalog, PlantaView);
            AddAnnotations(loose, system, frenteYs);

            var fondoDepths = new List<double>(offsets.Count);
            for (var k = 0; k < offsets.Count; k++) fondoDepths.Add(SelectiveDepthLayout.CabeceraDepthOfFondo(system, k));

            // Governing larguero cut length per master frente (the widest bay across fondos — it set the post pitch),
            // so the planta cotas measure the cut, not the post-to-post spacing.
            var beamLengths = new List<double>();
            for (var i = 0; i + 1 < frenteYs.Count; i++)
            {
                var maxLen = 0.0;
                for (var k = 0; k < offsets.Count; k++)
                {
                    var baysK = SelectiveDepthLayout.BaysOfFondo(system, k);
                    if (i < baysK.Count && baysK[i].BeamLength > maxLen) maxLen = baysK[i].BeamLength;
                }

                beamLengths.Add(maxLen);
            }

            SelectiveDimensions.AddPlanta(loose, system, PlantaView, frenteYs, offsets, fondoDepths, beamLengths);

            return new HeaderRunPlan(groups.Select(g => g.ToGroup()).ToList(), loose);
        }

        /// <summary>
        /// The planta as a flat instance list: <see cref="BuildPlan"/> expanded (each group's pieces translated to
        /// every placement's frente Y) plus the loose largueros/annotations — the exact instances the pre-plan
        /// builder emitted, in the same per-post order. Kept for the preview/BOM consumers and the tests.
        /// </summary>
        public IReadOnlyList<HeaderBlockInstance> Build(SelectiveRackSystem system, RackCatalog catalog)
        {
            var plan = BuildPlan(system, catalog);
            var instances = new List<HeaderBlockInstance>();

            // Expand placements in ascending frente Y (= post order) so the flat list keeps the historical
            // ordering: post 0's frame first, …, then largueros, then annotations.
            var placed = new List<KeyValuePair<HeaderPlacement, HeaderGroup>>();
            foreach (var group in plan.Headers)
            {
                foreach (var placement in group.Placements)
                {
                    placed.Add(new KeyValuePair<HeaderPlacement, HeaderGroup>(placement, group));
                }
            }

            foreach (var pair in placed.OrderBy(p => p.Key.InsertionY))
            {
                foreach (var instance in pair.Value.Instances)
                {
                    instances.Add(Translated(instance, pair.Key));
                }
            }

            instances.AddRange(plan.LooseInstances);
            return instances;
        }

        /// <summary>A group instance shifted to its placement (planta placements only translate — never mirror).</summary>
        private static HeaderBlockInstance Translated(HeaderBlockInstance source, HeaderPlacement placement)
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
                ConnectionAnchor = new Point2D(source.ConnectionAnchor.X + placement.InsertionX, source.ConnectionAnchor.Y + placement.InsertionY),
                Insertion = new Point2D(source.Insertion.X + placement.InsertionX, source.Insertion.Y + placement.InsertionY)
            };

            foreach (var pair in source.DynamicParameters)
            {
                clone.DynamicParameters[pair.Key] = pair.Value;
            }

            return clone;
        }

        /// <summary>Standard frames share a definition when the drawing-relevant inputs match: the resolved post
        /// height (rounded so float noise can't split identical posts), the post peralte and the fondo.</summary>
        private static string GroupKey(double resolvedHeight, double framePeralte, double depth)
            => string.Format(CultureInfo.InvariantCulture, "{0:R}|{1:R}|{2:R}", Math.Round(resolvedHeight, 4), framePeralte, depth);

        /// <summary>A fondo's post-height fallback: the tallest of its bays, else the run height (for a level-less fondo).</summary>
        private static double FondoHeightFallback(IList<SelectiveBay> bays, double systemHeight)
        {
            var h = 0.0;
            if (bays != null)
            {
                foreach (var bay in bays)
                {
                    if (bay.Height > h) h = bay.Height;
                }
            }

            return h > 0.0 ? h : systemHeight;
        }

        /// <summary>Builds a frame's pieces ONCE at the local origin (Y=0) and registers the group.</summary>
        private PlantaGroupBuilder NewGroup(List<PlantaGroupBuilder> groups, RackFrameConfiguration cabecera, RackCatalog catalog, double framePeralte, bool drawBasePlate)
        {
            var pieces = new List<HeaderBlockInstance>();
            foreach (var instance in frameBuilder.BuildForSystem(cabecera, catalog, framePeralte))
            {
                if (!drawBasePlate && instance.Role == HeaderBlockRole.BasePlate)
                {
                    continue; // "Dibujar placa base" toggle off
                }

                pieces.Add(instance);
            }

            var name = "PLANTA_CAB_" + (groups.Count + 1).ToString(CultureInfo.InvariantCulture);
            var group = new PlantaGroupBuilder(name, pieces);
            groups.Add(group);
            return group;
        }

        private sealed class PlantaGroupBuilder
        {
            public PlantaGroupBuilder(string name, IReadOnlyList<HeaderBlockInstance> instances)
            {
                Name = name;
                Instances = instances;
                Placements = new List<HeaderPlacement>();
            }

            public string Name { get; }
            public IReadOnlyList<HeaderBlockInstance> Instances { get; }
            public List<HeaderPlacement> Placements { get; }

            public HeaderGroup ToGroup() => new HeaderGroup(Name, Instances, Placements);
        }

        /// <summary>Planta text labels: a number per frente (bay) at its mid-Y on the left, and the rack name on top.
        /// Levels aren't numbered here — in the top-down view they overlap (they only read in frontal/lateral).</summary>
        private static void AddAnnotations(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, IReadOnlyList<double> frenteYs)
        {
            var h = SelectiveAnnotations.TextHeightFor(system.AnnotationScale);
            var gap = h + SelectiveAnnotations.Margin;

            if (system.NumberFronts)
            {
                for (var i = 0; i + 1 < frenteYs.Count; i++) // one per bay (between consecutive frames)
                {
                    var centerY = (frenteYs[i] + frenteYs[i + 1]) / 2.0;
                    instances.Add(SelectiveAnnotations.Label(SelectiveAnnotations.Num(i + 1), PlantaView, new Point2D(-gap, centerY), h));
                }
            }

            if (system.DrawRackName && !string.IsNullOrWhiteSpace(system.Name) && frenteYs.Count > 0)
            {
                var topY = frenteYs[frenteYs.Count - 1] + gap;
                instances.Add(SelectiveAnnotations.Label(system.Name.Trim(), PlantaView, new Point2D(0.0, topY), h * 1.5));
            }
        }

        /// <summary>
        /// Per bay and per fondo, a FRONT larguero at that fondo's front post (X=offset) and a BACK one at its back
        /// post (X=offset+fondo), running along Y from the frame's larguero troquel with LONGITUD = the beam length.
        /// The troquel slides with the post peralte (its PLANTA Y-slope). EACH fondo uses ITS OWN levels: a fondo whose
        /// bay has no levels (an empty frente / column) draws no larguero there. A "medio frente" bay draws a front+back
        /// larguero per LOADED tramo, each at that tramo's left post along Y. A single fondo keeps the historical
        /// front-at-0 / back-at-fondo pair.
        /// </summary>
        private static void AddLargueros(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> frenteYs, IReadOnlyList<double> offsets, IReadOnlyList<double> troquelXs)
        {
            var troquelEntry = catalog?.ConnectionLayout.FindConnectionLayout(system.PostId, SelectiveRackDefaults.PostBeamPoint, PlantaView);

            // Iterate the MASTER frente count (frenteYs = longest fondo). A fondo shorter than the master simply has no
            // bay at frente i (the inner `i >= bays.Count` guard skips it), so a corner layout draws each row's real span.
            for (var i = 0; i + 1 < frenteYs.Count; i++)
            {
                // The troquel/mate is a horizontal property (shared grid, per-frame peralte) — compute once per bay.
                // The ménsula overhang (INICIO_PERFIL) is already baked into the frame spacing by SelectivePostGeometry,
                // so it is NOT subtracted here.
                var postParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = SelectivePostGeometry.PostPeralteAt(system, i) };
                var troquel = SelectivePostGeometry.Resolve(troquelEntry, postParams);
                var mateY = frenteYs[i] + troquel.Y;

                for (var k = 0; k < offsets.Count; k++)
                {
                    var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                    if (i >= bays.Count || bays[i].Levels.Count == 0)
                    {
                        continue; // empty frente (column) in this fondo
                    }

                    var bay = bays[i];
                    // I-75: the back line is the level's back larguero (the front one unless the cell names its own).
                    // I-78: each line is the first level that carries a larguero on that side; a side no level carries has no line. A bay
                    // whose levels all have both sides draws what it always drew (its first level on each line).
                    var front = FirstWith(bay, l => l.HasFrontBeam);
                    var back = FirstWith(bay, l => l.HasBackBeam);
                    // In plan the levels collapse onto one line — one front + one back per bay. The level whose block decides whether the bay
                    // is drawn is the first level with a line (level 0 when its larguero is on both sides, as always).
                    var level = front ?? back ?? bay.Levels[0];
                    var block = catalog?.Blocks.FindBlock(level.BeamId, PlantaView)?.BlockName;
                    if (string.IsNullOrWhiteSpace(block))
                    {
                        continue;
                    }

                    var frontId = front?.BeamId ?? level.BeamId;
                    var frontBlock = string.Equals(frontId, level.BeamId, StringComparison.OrdinalIgnoreCase)
                        ? block
                        : catalog?.Blocks.FindBlock(frontId, PlantaView)?.BlockName ?? block;
                    var backId = (back ?? level).BackBeamOrFront;
                    var backBlock = string.Equals(backId, level.BeamId, StringComparison.OrdinalIgnoreCase)
                        ? block
                        : catalog?.Blocks.FindBlock(backId, PlantaView)?.BlockName ?? block;
                    var frontPeralte = (front ?? level).BeamPeralte;
                    var backPeralte = (back ?? level).BeamPeralte;

                    // This fondo: front post at X=offset, back post at X=offset+ITS fondo (depth); LONGITUD runs along Y.
                    var offset = offsets[k];
                    var depthK = SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                    var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
                    var tramos = SelectiveMedioFrente.Resolve(bay, troquelXs[i], inicioX);

                    if (tramos == null)
                    {
                        // Full bay: one front + one back larguero spanning the bay.
                        if (front != null) AddLarguero(instances, frontId, frontBlock, new Point2D(offset + troquel.X, mateY), bay.BeamLength, frontPeralte, mirrored: false);
                        if (back != null) AddLarguero(instances, backId, backBlock, new Point2D(offset + depthK - troquel.X, mateY), bay.BeamLength, backPeralte, mirrored: true);
                        continue;
                    }

                    // Split bay: a front + back larguero per LOADED tramo, each at its left post's troquel along Y.
                    foreach (var tramo in tramos)
                    {
                        if (!tramo.Loaded) continue;
                        var tramoY = mateY + tramo.StartOffset;
                        if (front != null) AddLarguero(instances, frontId, frontBlock, new Point2D(offset + troquel.X, tramoY), tramo.Length, frontPeralte, mirrored: false);
                        if (back != null) AddLarguero(instances, backId, backBlock, new Point2D(offset + depthK - troquel.X, tramoY), tramo.Length, backPeralte, mirrored: true);
                    }
                }
            }
        }

        // I-78: the first level of the bay (bottom up) that matches, or null.
        private static SelectiveLevel FirstWith(SelectiveBay bay, Func<SelectiveLevel, bool> match)
        {
            foreach (var level in bay.Levels)
            {
                if (match(level)) return level;
            }

            return null;
        }

        /// <summary>
        /// Separadores in PLANTA (doble profundidad): per frente post, one spacer per GAP between adjacent reaching
        /// fondos, spanning X from fondo k's back post to fondo k+1's front post (LONGITUD = the gap). The vertical
        /// stack that the lateral shows collapses to one line in top view. Anchored on the back post's PLANTA
        /// <c>TROQUEL_SEPARADOR</c> (its Y slides with the post peralte), mated by the separador's <c>TROQUEL_CABECERA</c>.
        /// </summary>
        private static void AddSeparadores(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> frenteYs, IReadOnlyList<double> offsets, SelectiveCabeceraPresence presence)
        {
            if (offsets.Count < 2)
            {
                return; // needs a gap
            }

            var block = catalog?.Blocks.FindBlock(DynamicRackDefaults.SeparatorCatalogId, PlantaView)?.BlockName;
            var separatorMate = CatalogLookup.Local(catalog, DynamicRackDefaults.SeparatorCatalogId, DynamicRackDefaults.SeparatorMatePoint, PlantaView);
            var troquelEntry = catalog?.ConnectionLayout.FindConnectionLayout(system.PostId, DynamicRackDefaults.SeparatorPostPoint, PlantaView);

            for (var i = 0; i < frenteYs.Count; i++)
            {
                // Reaching fondos, adjacent pairs and gaps: the shared physical topology (I-22, E6). The planta
                // collapses each gap to a single line at this frente.
                var gaps = SelectiveSeparadorPlan.GapsAt(system, i, presence);
                if (gaps.Count == 0)
                {
                    continue;
                }

                // The post's TROQUEL_SEPARADOR (PLANTA) — its Y slides with the post peralte, so resolve with it.
                var postParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = SelectivePostGeometry.PostPeralteAt(system, i) };
                var troquel = SelectivePostGeometry.Resolve(troquelEntry, postParams);

                foreach (var gap in gaps)
                {
                    var structural = SelectiveCabeceraAuthority.SeparatorAt(system, catalog, gap, i);
                    if (structural != null)
                    {
                        instances.Add(structural.InPlanta(new Point2D(gap.BackOffset, frenteYs[i]), gap.Length));
                    }
                    else if (!string.IsNullOrWhiteSpace(block))
                    {
                        var anchor = new Point2D(gap.BackOffset - troquel.X, frenteYs[i] + troquel.Y);
                        instances.Add(SelectiveSeparadorPlacement.Separador(block, PlantaView, anchor, separatorMate, gap.Length));
                    }
                }
            }
        }

        /// <summary>
        /// Larguero topes (rear pallet stops) in PLANTA: at the back post of each tope fondo (central shared, or the
        /// central pair per-fondo), one per bay whose (frente,level) grid has any level on (the lateral's vertical stack
        /// collapses to a line in top view), spanning the frente (Y) with LONGITUD = the bay's larguero + ¼". Anchored on
        /// the (mirrored) back post's PLANTA <c>TROQUEL_TOPE</c> (Y slides with peralte). A "medio frente" bay draws a
        /// tope per LOADED tramo (its own length, at that tramo's post along Y), like the largueros do.
        /// </summary>
        private static void AddTopes(ICollection<HeaderBlockInstance> instances, SelectiveRackSystem system, RackCatalog catalog, IReadOnlyList<double> frenteYs, IReadOnlyList<double> offsets)
        {
            var topes = SelectiveSafetyPlacement.EnabledOfType(system, catalog, PlantaView, SelectiveSafetyPlacement.TopeType);
            if (topes.Count == 0 || string.IsNullOrWhiteSpace(system.PostId))
            {
                return;
            }

            var rules = SelectiveTopePlan.Rules(system); // I-72 A-15: the point of the post of the cabecera type, and the tope's own on a CPS
            var tope = topes[0];
            var selection = tope.Selection;
            var saque = SelectiveTopePlacement.Saque(selection);
            foreach (var spot in SelectiveTopePlan.Build(system, catalog))
            {
                var f = spot.Fondo;
                if (f < 0 || f >= offsets.Count)
                {
                    continue;
                }

                // Both spots of a per-fondo pair flank the CENTRAL GAP: fondo c's back post, and fondo c+1's FRONT post.
                var postX = spot.AtFront ? offsets[f] : offsets[f] + SelectiveDepthLayout.CabeceraDepthOfFondo(system, f);

                foreach (var cell in spot.Cells)
                {
                    var i = cell.Frente;
                    if (i >= frenteYs.Count)
                    {
                        continue;
                    }

                    var troquelEntry = catalog?.ConnectionLayout.FindConnectionLayout(
                        SelectiveTopePlan.AnchorPostId(system, catalog, f, i, spot.AtFront), rules.TopePostPoint, PlantaView);
                    var postParams = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = SelectivePostGeometry.PostPeralteAt(system, i) };
                    var troquel = SelectivePostGeometry.Resolve(troquelEntry, postParams);
                    var mateX = spot.AtFront ? postX + troquel.X : postX - troquel.X; // the troquel of the tope, facing the gap

                    // The vertical stack collapses to one planta line per LOADED tramo (the plan already dropped off-cells).
                    foreach (var segment in cell.Segments)
                    {
                        var mate = new Point2D(mateX, frenteYs[i] + segment.StartOffset + troquel.Y);
                        var at = SelectiveTopePlan.Insertion(system, catalog, tope.PieceId, PlantaView, mate, spot.Mirror);
                        instances.Add(SelectiveTopePlacement.Tope(tope.PieceId, tope.Block, PlantaView, at.X, at.Y, saque, longitud: segment.Longitud, mirroredX: spot.Mirror, anchor: mate));
                    }
                }
            }
        }

        private static void AddLarguero(ICollection<HeaderBlockInstance> instances, string beamId, string block, Point2D insertion, double longitud, double peralte, bool mirrored)
        {
            var beam = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Beam,
                PieceId = beamId,
                BlockName = block,
                View = PlantaView,
                MirroredX = mirrored,
                Insertion = insertion,
                ConnectionAnchor = insertion
            };
            beam.DynamicParameters[SelectiveRackDefaults.LengthParam] = longitud;
            beam.DynamicParameters[SelectiveRackDefaults.PeralteParam] = peralte;
            instances.Add(beam);
        }
    }
}
