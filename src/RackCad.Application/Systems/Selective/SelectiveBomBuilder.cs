using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Larguero;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Bill of materials for a RESOLVED selective rack, expressed by COMPONENT: every frame position (and medio-frente
    /// intermediate post) is a <b>cabecera</b> (a full frame — 2 posts + base plates + celosía, via <see cref="BomBuilder"/>,
    /// the same module the standalone cabecera uses), and every load beam is a <b>larguero</b> component (its profile +
    /// 2 ménsulas). Each component expands to its per-unit pieces; <see cref="BillOfMaterials"/> flattens ×quantity for the
    /// piece total. Cabecera frames already include front AND back posts, so they are counted once per frame; largueros
    /// double for the front + back of each bay. Every fondo contributes its OWN content (doble profundidad). Pure; no AutoCAD.
    /// </summary>
    public static class SelectiveBomBuilder
    {
        public const string Post = "Poste";
        public const string BasePlate = "Placa base";
        public const string Beam = "Larguero";
        public const string Mensula = "Ménsula";
        public const string Safety = "Seguridad";
        public const string Separador = "Separador";
        public const string Tope = "Tope";
        public const string Parrilla = "Parrilla";

        /// <summary>The component BOM of a resolved system: cabeceras (per frame) + largueros (per beam), each with its pieces.</summary>
        public static BillOfMaterials Build(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null || system.Bays.Count == 0)
            {
                return new BillOfMaterials(new List<BomComponent>());
            }

            // I-72 A-7: the reason names the fondo and the front, so it is asked here for the whole rack.
            SelectiveStructuralBeams.Require(system, catalog);

            var components = new List<BomComponent>();
            AddCabeceraComponents(components, system, catalog);
            AddLargueroComponents(components, system, catalog);
            AddSafetyComponents(components, system, catalog);
            AddDesviadorComponents(components, system, catalog);
            AddSeparadorComponents(components, system, catalog);
            AddTopeComponents(components, system, catalog);
            AddParrillaComponents(components, system, catalog);
            return new BillOfMaterials(components);
        }

        /// <summary>
        /// Runs a view <paramref name="build"/> with the DECORATION flags off (tarimas, cotas, numeracion, nombre) and
        /// restores them after. The BOM only keeps Beam/Safety roles, so decorations never enter a count — but a
        /// 20-frente x 4-fondo rack with "Mostrar tarimas" on used to materialize thousands of pallet/dimension
        /// instances per BOM build just to be discarded, and RACKBOMTOTAL multiplies that by every rack in the drawing.
        /// </summary>
        private static IReadOnlyList<HeaderBlockInstance> BuildForCounting(SelectiveRackSystem system, Func<SelectiveRackSystem, IReadOnlyList<HeaderBlockInstance>> build)
        {
            var pallets = system.DrawPallets;
            var dimensions = system.Dimensions;
            var fronts = system.NumberFronts;
            var levels = system.NumberLevels;
            var name = system.DrawRackName;
            system.DrawPallets = false;
            system.Dimensions = DimensionDetail.None;
            system.NumberFronts = false;
            system.NumberLevels = false;
            system.DrawRackName = false;
            try
            {
                return build(system);
            }
            finally
            {
                system.DrawPallets = pallets;
                system.Dimensions = dimensions;
                system.NumberFronts = fronts;
                system.NumberLevels = levels;
                system.DrawRackName = name;
            }
        }

        /// <summary>
        /// The PLANTA the BOM counts the botas and the protectores laterales from (decorations off). The table by post of the RackCad
        /// window (<see cref="SelectivePostSafetySummary"/>) reads the same instances, so its columns add up to these lines.
        /// </summary>
        internal static IReadOnlyList<HeaderBlockInstance> CountingPlanta(SelectiveRackSystem system, RackCatalog catalog)
            => BuildForCounting(system, s => new SelectivePlantaBuilder().Build(s, catalog));

        /// <summary>
        /// The LATERAL cortes the BOM counts the separadores from (one corte per post of the master run, with its vertical stack). Shared
        /// with <see cref="SelectivePostSafetySummary"/> for the same reason as <see cref="CountingPlanta"/>.
        /// </summary>
        internal static IReadOnlyList<SelectiveCorte> CountingCortes(SelectiveRackSystem system, RackCatalog catalog)
            => new SelectiveLateralBuilder().Cortes(system, catalog);

        // ---- Safety accessories: one component per element (the bota itself IS the component), counted from the drawing ----

        /// <summary>A safety element no view draws: its quantity is the one written by hand (a guide, a forklift guard, one the catalogue lost).</summary>
        internal static bool IsCountedByHand(SafetyElementCatalogEntry element)
            => element == null || !new[]
            {
                SelectiveSafetyPlacement.BotaType, SelectiveSafetyPlacement.LateralType, SelectiveSafetyPlacement.TopeType, SelectiveSafetyPlacement.ParrillaType,
                SelectiveSafetyDefaults.DesviadorType,
            }.Any(type => SelectiveSafetyDefaults.IsType(element.Type, type));

        private static void AddSafetyComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system.SafetySelections == null || system.SafetySelections.Count == 0)
            {
                return;
            }

            // Count what the drawing actually places, by piece id — "en base al dibujo sería el BOM". Botas are a
            // SYSTEM-level element (front + back of the whole depth, not per fondo), so count them from the PLANTA, which
            // carries that placement. An element that draws nothing yet (no block/rule) falls back to its manual quantity.
            var drawn = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            // The LONGITUD each protector lateral was drawn with (the span of its line of posts) and how many of each: a rack
            // whose fondos do not have the same fronts has laterales of more than one length (I-72, decisions §35).
            var drawnLongitudes = new Dictionary<string, SortedDictionary<double, (double Longitud, int Count)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var instance in CountingPlanta(system, catalog))
            {
                if (instance.Role != HeaderBlockRole.Safety || string.IsNullOrWhiteSpace(instance.PieceId))
                {
                    continue;
                }

                drawn[instance.PieceId] = drawn.TryGetValue(instance.PieceId, out var count) ? count + 1 : 1;
                if (instance.DynamicParameters.TryGetValue(SelectiveRackDefaults.LengthParam, out var lp) && lp > 0.0)
                {
                    if (!drawnLongitudes.TryGetValue(instance.PieceId, out var byLength))
                    {
                        drawnLongitudes[instance.PieceId] = byLength = new SortedDictionary<double, (double Longitud, int Count)>();
                    }

                    var key = Math.Round(lp, 4);
                    byLength[key] = byLength.TryGetValue(key, out var same) ? (same.Longitud, same.Count + 1) : (lp, 1);
                }
            }

            // Each safety element is its OWN component named after the piece (not wrapped under a generic node).
            foreach (var selection in system.SafetySelections)
            {
                if (selection == null || string.IsNullOrWhiteSpace(selection.ElementId))
                {
                    continue;
                }

                var element = catalog?.SafetyElements?.FirstOrDefault(s => string.Equals(s?.Id, selection.ElementId, StringComparison.OrdinalIgnoreCase));

                // Grid-driven families are counted by their pure placement plans, not from the collapsed PLANTA view.
                if (element != null
                    && (SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyPlacement.TopeType)
                        || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyPlacement.ParrillaType)
                        || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.DesviadorType)))
                {
                    continue;
                }

                // A DRAWABLE element (bota/lateral) is counted ONLY from the drawing — 0 if it draws nothing (e.g. a bota
                // fully replaced by laterales). The manual quantity is the fallback ONLY for elements with no draw rule yet.
                var quantity = IsCountedByHand(element)
                    ? selection.Quantity
                    : (drawn.TryGetValue(selection.ElementId, out var drawnCount) ? drawnCount : 0);
                if (quantity <= 0)
                {
                    continue;
                }

                var label = element?.Label ?? selection.ElementId;

                // A protector lateral reports a LENGTH = its drawn LONGITUD (the span of its line of posts) + the guide overhang,
                // one component per length it is drawn with, the shortest first; a bota has none.
                var isLateral = element != null && SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyPlacement.LateralType);
                if (isLateral && drawnLongitudes.TryGetValue(selection.ElementId, out var lengths))
                {
                    foreach (var sameLength in lengths.Values)
                    {
                        Add(sameLength.Longitud + SelectiveSafetyPlacement.LateralLengthAllowance, Math.Min(sameLength.Count, quantity));
                        quantity -= Math.Min(sameLength.Count, quantity);
                    }
                }

                // What is left has no drawn length: a bota, an element with no draw rule yet, or a lateral drawn without LONGITUD.
                if (quantity > 0)
                {
                    Add(0.0, quantity);
                }

                void Add(double length, int count)
                {
                    if (count <= 0)
                    {
                        return;
                    }

                    components.Add(new BomComponent
                    {
                        Category = Safety,
                        ProfileId = selection.ElementId,
                        Description = label,
                        Length = length,
                        Quantity = count,
                        Pieces = new List<BomLine>
                        {
                            new BomLine { Category = Safety, ProfileId = selection.ElementId, Description = label, Length = length, Quantity = 1 }
                        }
                    });
                }
            }
        }

        private static void AddDesviadorComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            var selection = SelectiveSafetyFamilies.SelectedOfType(
                system?.SafetySelections,
                catalog?.SafetyElements,
                SelectiveSafetyDefaults.DesviadorType);
            if (selection == null)
            {
                return;
            }

            var plan = SelectiveDesviadorPlan.Build(system, catalog, selection);
            if (plan.PhysicalQuantity <= 0)
            {
                return;
            }

            var label = catalog?.SafetyElements?.FirstOrDefault(s => string.Equals(s?.Id, selection.ElementId, StringComparison.OrdinalIgnoreCase))?.Label
                        ?? selection.ElementId;
            components.Add(new BomComponent
            {
                Category = Safety,
                ProfileId = selection.ElementId,
                Description = label,
                Length = plan.Longitud,
                Quantity = plan.PhysicalQuantity,
                Pieces = new List<BomLine>
                {
                    new BomLine
                    {
                        Category = Safety,
                        ProfileId = selection.ElementId,
                        Description = label,
                        Length = plan.Longitud,
                        Quantity = 1
                    }
                }
            });
        }

        // ---- Separadores (doble profundidad): the drawn spacer beams, one component per distinct length ----

        private static void AddSeparadorComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            // Count from the LATERAL cortes — that view carries the full vertical stack (the planta collapses it to one
            // line per frente). Group by LONGITUD (the fondo gap): different gaps are different cut lengths.
            var byPiece = new Dictionary<(string Id, double Length), int>();
            foreach (var corte in CountingCortes(system, catalog))
            {
                foreach (var instance in corte.Largueros)
                {
                    if (instance.Role != HeaderBlockRole.Separator)
                    {
                        continue;
                    }

                    var key = (instance.PieceId, Round(Param(instance, SelectiveRackDefaults.LengthParam)));
                    byPiece[key] = byPiece.TryGetValue(key, out var quantity) ? quantity + 1 : 1;
                }
            }

            foreach (var entry in byPiece.OrderBy(piece => piece.Key.Length).ThenBy(piece => piece.Key.Id, StringComparer.Ordinal))
            {
                var (id, length) = entry.Key;
                var label = catalog?.DescribeId(id) ?? id;
                var quantity = entry.Value;
                components.Add(new BomComponent
                {
                    Category = Separador,
                    ProfileId = id,
                    Description = label,
                    Length = length,
                    Quantity = quantity,
                    Pieces = new List<BomLine>
                    {
                        new BomLine { Category = Separador, ProfileId = id, Description = label, Length = length, Quantity = 1 }
                    }
                });
            }
        }

        // ---- Larguero topes: one per (bay, level) at the central fondo's back; grouped by length ----

        private static void AddTopeComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            var topes = SelectiveSafetyPlacement.EnabledOfType(system, catalog, SelectiveLateralBuilder.LateralView, SelectiveSafetyPlacement.TopeType);
            if (topes.Count == 0)
            {
                return;
            }

            // One tope per larguero (bay × level, per loaded tramo of a medio-frente bay) at the CENTRAL fondo — counted
            // from the model, matching the per-tramo drawing (the lateral shows each end-on, the planta splits by tramo).
            // Count the physical topes resolved once by SelectiveTopePlan: one piece per grid-on level per loaded
            // tramo, grouped by length (I-22, E6). The lateral draws each end-on and the planta splits by tramo.
            var byLength = new Dictionary<double, int>();
            var order = new List<double>();
            foreach (var spot in SelectiveTopePlan.Build(system, catalog))
            {
                foreach (var cell in spot.Cells)
                {
                    foreach (var segment in cell.Segments)
                    {
                        var key = Round(segment.Longitud);
                        if (!byLength.ContainsKey(key))
                        {
                            byLength[key] = 0;
                            order.Add(key);
                        }

                        byLength[key] += cell.LargueroYs.Count; // one piece per grid-on level of this tramo (the vertical stack)
                    }
                }
            }

            if (byLength.Count == 0)
            {
                return;
            }

            var id = topes[0].PieceId;
            var label = catalog?.SafetyElements?.FirstOrDefault(s => string.Equals(s?.Id, id, StringComparison.OrdinalIgnoreCase))?.Label ?? id;
            foreach (var length in order.OrderBy(l => l))
            {
                var quantity = byLength[length];
                components.Add(new BomComponent
                {
                    Category = Tope,
                    ProfileId = id,
                    Description = label,
                    Length = length,
                    Quantity = quantity,
                    Pieces = new List<BomLine>
                    {
                        new BomLine { Category = Tope, ProfileId = id, Description = label, Length = length, Quantity = 1 }
                    }
                });
            }
        }

        // ---- Parrillas (decks): one per (frente, level) grid-ON cell on every fondo, grouped by the frente width ----

        private static void AddParrillaComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system.SafetySelections == null)
            {
                return;
            }

            SelectiveSafetySelection selection = null;
            foreach (var sel in system.SafetySelections)
            {
                if (sel == null || string.IsNullOrWhiteSpace(sel.ElementId))
                {
                    continue;
                }

                var el = catalog?.SafetyElements?.FirstOrDefault(s => string.Equals(s?.Id, sel.ElementId, StringComparison.OrdinalIgnoreCase));
                if (el != null && SelectiveSafetyDefaults.IsType(el.Type, SelectiveSafetyPlacement.ParrillaType))
                {
                    selection = sel;
                    break;
                }
            }

            if (selection == null)
            {
                return;
            }

            // ONE deck per tarima (the level's frente/count, or the manual override width), on every fondo's grid-ON
            // cells, grouped by the deck FRENTE — exactly the rows SelectiveFrontalBuilder draws, so the BOM agrees.
            var byLength = new Dictionary<double, int>();
            var order = new List<double>();
            var overrideFrente = selection.ParrillaFrente;
            var overrideCount = selection.ParrillaCantidad;
            var offCells = SelectiveSafetyGrid.OffCellKeys(selection.ParrillaOffCells);

            void AddRow(SelectiveParrillaPlan.LoadRow row)
            {
                var (frente, count) = SelectiveFrontalBuilder.ParrillaRow(row.Span, row.PalletFrente, row.PalletCount, overrideFrente, overrideCount, row.FitToSpan);
                if (frente <= 0.0 || count <= 0)
                {
                    return;
                }

                var key = Round(frente);
                if (!byLength.ContainsKey(key))
                {
                    byLength[key] = 0;
                    order.Add(key);
                }

                byLength[key] += count;
            }

            // Consume the shared per-(frente, level) load-row plan once (aggregated across every fondo), skipping the
            // off cells; the BOM sums the same rows the frontal draws, grouped by deck frente (I-22, E6).
            foreach (var cell in SelectiveParrillaPlan.Cells(system, catalog))
            {
                if (offCells.Contains((cell.Frente, cell.Level)))
                {
                    continue;
                }

                foreach (var row in cell.Rows)
                {
                    AddRow(row);
                }
            }

            if (byLength.Count == 0)
            {
                return;
            }

            var id = selection.ElementId;
            var label = catalog?.SafetyElements?.FirstOrDefault(s => string.Equals(s?.Id, id, StringComparison.OrdinalIgnoreCase))?.Label ?? id;
            foreach (var length in order.OrderBy(l => l))
            {
                components.Add(new BomComponent
                {
                    Category = Parrilla,
                    ProfileId = id,
                    Description = label,
                    Length = length,
                    Quantity = byLength[length],
                    Pieces = new List<BomLine>
                    {
                        new BomLine { Category = Parrilla, ProfileId = id, Description = label, Length = length, Quantity = 1 }
                    }
                });
            }
        }

        // ---- Cabeceras: one component per distinct frame (grouped by its exact piece recipe) ----

        private static void AddCabeceraComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            // Each selective frame IS a cabecera; reuse the same component grouping the standalone/dynamic cabecera BOM uses.
            components.AddRange(BomBuilder.SystemComponents(EnumerateCabeceras(system, catalog), catalog));
        }

        // I-75: the railing post of a frame — the front post of fondo 0 and the back post of the last fondo.
        private static CabeceraPosts WithRailing(SelectiveRackSystem system, RackFrameConfiguration cabecera, int fondo, int fondoCount, int post)
            => new CabeceraPosts(
                cabecera,
                fondo == 0 ? SelectivePostGeometry.PostExtensionAt(system, post, back: false) : 0.0,
                fondo == fondoCount - 1 ? SelectivePostGeometry.PostExtensionAt(system, post, back: true) : 0.0);

        /// <summary>
        /// Why a cabecera of a structural rack cannot be produced (its celosía does not fit on a post that low); null when they all can, and always
        /// in a formed rack. Asked over the cabeceras that are drawn and counted, so it is the reason they would give (I-74 Lote 18).
        /// </summary>
        internal static string CabeceraBlockReason(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null || !HeaderConstructionRules.For(system.HeaderConstruction).IsStructural) return null;
            try
            {
                foreach (var _ in EnumerateCabeceras(system, catalog)) { }
                return null;
            }
            catch (Shared.RackOutputBlockedException ex)
            {
                return ex.Message;
            }
        }

        /// <summary>Every cabecera (frame) in the system: per fondo, one per frame position (custom on fondo 0, else a
        /// standard frame at that fondo's height/depth) plus one per medio-frente tramo boundary. Mirrors the planta.</summary>
        private static IEnumerable<CabeceraPosts> EnumerateCabeceras(SelectiveRackSystem system, RackCatalog catalog)
        {
            var factory = new RackFrameConfigurationFactory(catalog);
            var memberBuilder = new BracingPanelMemberBuilder(); // materializes the celosía into Members so the BOM counts it
            var template = RackFrameTemplateCatalog.FindStandardOrDefault();
            var fondoCount = SelectiveDepthLayout.Count(system);
            var troquelXs = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs; // for the medio-frente tramo layout
            var presence = SelectiveCabeceraPresence.Of(system, catalog, troquelXs); // I-72 A-12: only the cabeceras that are placed

            for (var k = 0; k < fondoCount; k++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                var depthK = SelectiveDepthLayout.CabeceraDepthOfFondo(system, k);
                var fallbackK = FondoFallbackHeight(bays, system.Height);

                // Shared posts (frame positions): a fondo with C bays has C+1 posts.
                for (var i = 0; i < bays.Count + 1; i++)
                {
                    if (!presence.Frame(k, i))
                    {
                        continue; // no larguero of this fondo reaches this frame: it is not drawn, so it is not counted
                    }

                    // The custom cabecera of THIS (fondo, post) — I-43: the BOM counts the recipe each fondo really has.
                    var custom = SelectiveCabeceraAuthority.EffectiveCustomAt(system, k, i);
                    if (custom != null)
                    {
                        // A custom cabecera restored from persistence carries Horizontals + BracingPanels but an EMPTY
                        // Members list (derived data is regenerated on load), so materialize its celosía too — otherwise
                        // its travesaños/diagonales are silently dropped from the BOM (unlike a standard cabecera).
                        if (custom.Construction != FrameConstruction.StructuralBolted
                            && (custom.Members == null || custom.Members.Count == 0))
                        {
                            memberBuilder.RefreshPhysicalModel(custom);
                        }

                        yield return WithRailing(system, custom, k, fondoCount, i);
                    }
                    else
                    {
                        var height = SelectivePostGeometry.PostHeight(bays, i, fallbackK);
                        if (height > 0.0)
                        {
                            yield return WithRailing(system, StandardCabecera(system, catalog, factory, memberBuilder, template, height, depthK, i), k, fondoCount, i);
                        }
                    }
                }

                // Medio frente: each tramo boundary plants an intermediate cabecera (same height/depth as its bay).
                for (var i = 0; i < bays.Count && i < troquelXs.Count; i++)
                {
                    var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bays[i], SelectiveRackDefaults.View);
                    var tramos = SelectiveMedioFrente.Resolve(bays[i], troquelXs[i], inicioX);
                    if (tramos == null)
                    {
                        continue;
                    }

                    var height = bays[i].Height > 0.0 ? bays[i].Height : system.Height;
                    for (var t = 1; t < tramos.Count; t++)
                    {
                        if (!presence.Intermediate(k, i, t))
                        {
                            continue; // between two empty tramos: not drawn, not counted
                        }

                        yield return new CabeceraPosts(StandardCabecera(system, catalog, factory, memberBuilder, template, height, depthK, i), 0.0, 0.0);
                    }
                }
            }
        }

        /// <summary>A standard frame with its celosía materialized into Members (a fresh config, so it's safe to mutate),
        /// so <see cref="BomBuilder"/> counts the horizontals + diagonals — not just the posts + plates.</summary>
        private static RackFrameConfiguration StandardCabecera(
            SelectiveRackSystem system, RackCatalog catalog, RackFrameConfigurationFactory factory,
            BracingPanelMemberBuilder memberBuilder, RackFrameTemplate template, double height, double depth, int post)
        {
            var cabecera = SelectiveCabeceraAuthority.BuildStandard(system, catalog, factory, template, height, depth, post);
            if (cabecera.Construction == FrameConstruction.Formed)
            {
                memberBuilder.RefreshPhysicalModel(cabecera);
            }
            return cabecera;
        }

        // ---- Largueros: one component per distinct beam (profile + 2 ménsulas), counted on the front AND the back face ----

        private static void AddLargueroComponents(List<BomComponent> components, SelectiveRackSystem system, RackCatalog catalog)
        {
            var frontalBuilder = new SelectiveFrontalBuilder();
            var quantities = new Dictionary<(string Id, double Length, double Peralte), int>();
            var order = new List<(string, double, double)>();

            var fondoCount = SelectiveDepthLayout.Count(system);
            for (var k = 0; k < fondoCount; k++)
            {
                var countingView = SelectiveDepthLayout.FondoSystemView(system, k); // a fresh copy: safe to strip
                countingView.DrawPallets = false;
                countingView.Dimensions = DimensionDetail.None;
                countingView.NumberFronts = countingView.NumberLevels = countingView.DrawRackName = false;
                // I-75: the front face counts the front largueros and the back face the back ones, one each. A level without
                // its own back larguero gives the same key twice — exactly the old «×2 for the back one of the bay».
                foreach (var instance in frontalBuilder.Build(countingView, catalog).Concat(frontalBuilder.BuildBackFace(countingView, catalog)))
                {
                    if (instance.Role != HeaderBlockRole.Beam)
                    {
                        continue;
                    }

                    var key = (instance.PieceId, Round(Param(instance, SelectiveRackDefaults.LengthParam)), Round(Param(instance, SelectiveRackDefaults.PeralteParam)));
                    if (!quantities.ContainsKey(key))
                    {
                        quantities[key] = 0;
                        order.Add(key);
                    }

                    quantities[key] += 1;
                }
            }

            foreach (var key in order.OrderBy(k => k.Item2))
            {
                var (beamId, length, peralte) = key;
                // Reuse the single "one larguero = perfil + 2 ménsulas" recipe (also used by the standalone larguero editor).
                components.Add(LargueroBomBuilder.Component(catalog, beamId, length, peralte, mensulaOverride: null, quantity: quantities[key]));
            }
        }

        /// <summary>Delega en la regla unica (I-43, gate 8.6E); antes era una copia identica de la misma aritmetica.</summary>
        private static double FondoFallbackHeight(IList<SelectiveBay> bays, double systemHeight)
            => SelectivePostGeometry.FallbackHeight(bays, systemHeight);

        private static double Param(HeaderBlockInstance instance, string name)
            => instance.DynamicParameters.TryGetValue(name, out var value) ? value : 0.0;

        private static double Round(double value) => Math.Round(value, 2);
    }
}
