using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>
    /// Aggregates a whole dynamic system into a COMPONENT bill of materials. Header configurations repeat at every
    /// transverse post line; derived reinforced posts, separators, IN/OUT beams and intermediate beams are explicit
    /// structural components. Each front contributes one complete bed per lane and level without exposing its
    /// internal rail/roller recipe. Post-base safety follows planta while level-specific diverters follow both end
    /// cuts, so each family uses its complete physical projection without multiplying the BOM.
    /// </summary>
    public static class SystemBomBuilder
    {
        public const string Cama = "Cama";
        public const string InOutBeam = "Larguero IN/OUT";
        public const string IntermediateBeam = "Larguero intermedio";
        public const string Separator = "Separador";
        public const string DerivedPost = "Poste derivado";
        public const string ReinforcedPost = "Poste reforzado";

        public static BillOfMaterials Build(DynamicRackSystem system, RackCatalog catalog)
        {
            if (system == null)
            {
                return new BillOfMaterials(new List<BomComponent>());
            }

            var postLineCount = Math.Max(1, system.Fronts.Count + 1);
            var headerConfigurations = new List<RackFrameConfiguration>();
            for (var postIndex = 0; postIndex < postLineCount; postIndex++)
            {
                // I-33 (Owner): una frontera que no se construye tampoco se cotiza.
                if (!DynamicFrontActivation.BoundaryExists(system, postIndex))
                {
                    continue;
                }

                var range = DynamicDepthGeometry.CoverageAtPost(system, postIndex);
                foreach (var module in system.Modules.Where(module => range.Contains(module.Index + 1)
                             && module.IsHeader
                             && module.AssociatedFrameConfiguration != null))
                {
                    headerConfigurations.Add(DynamicFrontGeometry.HeaderConfigurationAtPost(
                        system,
                        module,
                        catalog,
                        postIndex));
                }
            }

            var components = BomBuilder.SystemComponents(headerConfigurations, catalog).ToList();
            AddDerivedPostComponents(components, system, catalog, postLineCount);
            AddSeparatorComponents(components, system, catalog, postLineCount);
            AddInOutBeamComponents(components, system, catalog);
            AddIntermediateBeamComponents(components, system, catalog);
            AddBedComponents(components, system, catalog);

            AddSafetyComponents(components, system, catalog);

            return new BillOfMaterials(components);
        }

        private static void AddSeparatorComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog,
            int postLineCount)
        {
            var modules = system.Modules.Where(module => module.Kind == DynamicRackModuleKind.Separator
                && module.Length > 0.0).ToList();
            if (modules.Count == 0)
            {
                return;
            }

            var quantities = new Dictionary<(string Id, double Length), int>();
            for (var postIndex = 0; postIndex < postLineCount; postIndex++)
            {
                // I-33 (Owner): sin frontera física no hay separadores anclados a ella.
                if (!DynamicFrontActivation.BoundaryExists(system, postIndex))
                {
                    continue;
                }

                foreach (var module in modules)
                {
                    if (!DynamicDepthGeometry.CoverageAtPost(system, postIndex).Contains(module.Index + 1))
                    {
                        continue;
                    }

                    // I-42 (A1B/H2) — la altura es la de ESTA linea EN ESTA PROFUNDIDAD, la misma autoridad que
                    // usan el corte lateral y las cabeceras. Con una altura por poste —el maximo de sus frentes
                    // adyacentes— un rack compuesto con lados de distinta altura compraba filas de separador de la
                    // zona alta tambien en la zona baja. Sin zonas declaradas responde exactamente lo de antes.
                    var structural = DynamicSeparatorGeometry.StructuralAt(system, module, catalog, postIndex, "LATERAL", out var height, out _, out var length);
                    var levelCount = structural?.Levels(height, system.SeparatorCountOverride, system.SeparatorSpacingOverride).Count
                        ?? DynamicSeparatorGeometry.Levels(system, catalog, height).Count;
                    var id = structural == null ? DynamicRackDefaults.SeparatorCatalogId : StructuralCabeceraIds.Separator;
                    if (structural == null) DynamicSeparatorGeometry.FormedAt(system, module, catalog, postIndex, 0.0, out _, out length);
                    var key = (id, Round(length));
                    quantities[key] = quantities.TryGetValue(key, out var current) ? current + levelCount : levelCount;
                }
            }

            foreach (var group in quantities.Where(item => item.Value > 0)
                         .OrderBy(item => item.Key.Length).ThenBy(item => item.Key.Id, StringComparer.Ordinal))
            {
                var (profileId, length) = group.Key;
                var description = catalog?.DescribeId(profileId) ?? profileId;
                components.Add(new BomComponent
                {
                    Category = Separator,
                    ProfileId = profileId,
                    Description = description,
                    Length = length,
                    Quantity = group.Value,
                    Pieces = new List<BomLine>
                    {
                        Piece(Separator, profileId, description, length, 1)
                    }
                });
            }
        }

        private static void AddInOutBeamComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog)
        {
            if (system.Fronts.Count == 0 || system.LoadBeamLevels.Count == 0)
            {
                return;
            }

            var quantities = new Dictionary<(string ProfileId, double Length, double Peralte), int>();
            foreach (var front in system.Fronts.Where(front => front != null))
            {
                for (var level = 1; level <= DynamicFrontActivation.EffectiveLoadLevels(front); level++)
                {
                    var configuration = DynamicRackLevelGeometry.At(system, front, level);
                    var key = (
                        string.IsNullOrWhiteSpace(configuration.InOutBeamCatalogId)
                            ? DynamicRackDefaults.InOutBeamCatalogId
                            : configuration.InOutBeamCatalogId,
                        Round(front.BeamLength),
                        Round(configuration.InOutBeamDepth));
                    quantities[key] = quantities.TryGetValue(key, out var current) ? current + 2 : 2;
                }
            }

            foreach (var group in quantities
                         .OrderBy(item => item.Key.ProfileId, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(item => item.Key.Length)
                         .ThenBy(item => item.Key.Peralte))
            {
                var profile = catalog?.BeamProfiles?.FirstOrDefault(entry => string.Equals(
                    entry?.Id,
                    group.Key.ProfileId,
                    StringComparison.OrdinalIgnoreCase));
                var description = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} · Peralte {1:0.##}\"",
                    profile?.Label ?? group.Key.ProfileId,
                    group.Key.Peralte);
                components.Add(new BomComponent
                {
                    Category = InOutBeam,
                    ProfileId = group.Key.ProfileId,
                    Description = description,
                    Length = group.Key.Length,
                    Quantity = group.Value,
                    Pieces = new List<BomLine>
                    {
                        Piece(InOutBeam, group.Key.ProfileId, description, group.Key.Length, 1)
                    }
                });
            }
        }

        private static void AddDerivedPostComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog,
            int postLineCount)
        {
            var offsets = system.GetDerivedPostOffsets();
            var postId = DynamicFrontGeometry.PostId(system, catalog);
            if (string.IsNullOrWhiteSpace(postId))
            {
                return;
            }

            var plateId = DynamicFrontGeometry.PlateId(system, catalog);
            var postDescription = catalog?.DescribeId(postId) ?? postId;
            var plateDescription = catalog?.DescribeId(plateId) ?? plateId ?? string.Empty;
            // I-72 A-9 (Owner): a structural reinforced post is two CPS channels on ONE base plate, «como una cabecera
            // reforzada». The formed one keeps a plate under each profile. The rule lives with the construction.
            var reinforcedPlates = HeaderConstructionRules.For(system.HeaderConstruction).ReinforcementHasOwnBasePlate ? 2 : 1;
            var grouped = new Dictionary<(double Primary, double Reinforcement), int>();
            for (var postIndex = 0; postIndex < postLineCount; postIndex++)
            {
                // I-33 (Owner): los postes derivados y sus refuerzos cuelgan de la frontera; si no existe, no se cotizan.
                if (!DynamicFrontActivation.BoundaryExists(system, postIndex))
                {
                    continue;
                }

                // I-40 (Owner): la altura del poste derivado por la autoridad unica —la de ESTA linea, luego la del
                // rack, y si ninguna la del poste en esa linea, que es el comportamiento historico—. El BOM y la
                // geometria leen exactamente la misma funcion.
                //
                // I-42 (A1B-D6): y se pregunta EN LA PROFUNDIDAD de cada poste derivado, no en la linea aplanada.
                // Un poste derivado vive en una X concreta, y en un rack compuesto esa X decide a que lado sirve:
                // con la altura por linea, los de la mitad baja se cotizaban con la altura de la mitad alta —el
                // dibujo los mostraba cortos y el BOM los compraba largos—. Sin zonas declaradas la respuesta es
                // exactamente la de antes.
                double HeightOf(double x) => Round(DynamicFrontGeometry.DerivedPostHeightAtPost(
                    system, postIndex, DynamicFrontGeometry.PostHeightAt(system, postIndex, x)));

                double ReinforcementOf(double primary) => system.DerivedPostReinforced
                    ? Round(system.DerivedPostReinforcementHeight.HasValue
                            && system.DerivedPostReinforcementHeight.Value > 0.0
                        ? system.DerivedPostReinforcementHeight.Value
                        : primary)
                    : 0.0;

                var range = DynamicDepthGeometry.CoverageAtPost(system, postIndex);
                foreach (var offset in offsets)
                {
                    var boundary = system.Modules
                        .Where(module => module.EndX <= offset + 1e-6)
                        .Select(module => module.Index + 1)
                        .DefaultIfEmpty(0)
                        .Max();
                    if (!range.Contains(boundary) || !range.Contains(boundary + 1))
                    {
                        continue;
                    }

                    var primary = HeightOf(offset);
                    var reinforcedKey = (primary, ReinforcementOf(primary));
                    grouped[reinforcedKey] = grouped.TryGetValue(reinforcedKey, out var current)
                        ? current + 1
                        : 1;
                }

                foreach (var offset in DynamicDepthGeometry.BoundaryPostOffsets(system, range))
                {
                    // The post that closes a Push Back or Dinamico structure is reinforced as a derived post is; any other boundary
                    // post stays one profile.
                    var closes = DynamicDepthGeometry.ClosingPostSide(system, offset) != DynamicClosingPostSide.None;
                    var height = HeightOf(offset);
                    var boundaryKey = (height, Reinforcement: closes ? ReinforcementOf(height) : 0.0);
                    grouped[boundaryKey] = grouped.TryGetValue(boundaryKey, out var current)
                        ? current + 1
                        : 1;
                }
            }

            foreach (var group in grouped.OrderBy(item => item.Key.Primary))
            {
                var reinforced = group.Key.Reinforcement > 0.0;
                var pieces = new List<BomLine>
                {
                    Piece(BomBuilder.Post, postId, postDescription, group.Key.Primary, 1)
                };
                if (reinforced)
                {
                    // It is a second physical post. The component category communicates that the logical support is
                    // reinforced while the flat piece BOM still totals both post profiles as posts.
                    pieces.Add(Piece(BomBuilder.Post, postId, postDescription, group.Key.Reinforcement, 1));
                }

                if (!string.IsNullOrWhiteSpace(plateId))
                {
                    pieces.Add(Piece(
                        BomBuilder.BasePlate,
                        plateId,
                        plateDescription,
                        0.0,
                        reinforced ? reinforcedPlates : 1));
                }

                components.Add(new BomComponent
                {
                    Category = reinforced ? ReinforcedPost : DerivedPost,
                    ProfileId = postId,
                    Description = reinforced ? ReinforcedPost : DerivedPost,
                    Length = group.Key.Primary,
                    Quantity = group.Value,
                    Pieces = pieces
                });
            }
        }

        private static void AddIntermediateBeamComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog)
        {
            if (system.Fronts.Count == 0)
            {
                return;
            }

            var postId = DynamicFrontGeometry.PostId(system, catalog);
            // Only the COUNT of the supports is asked here; the point is the one their drawing uses (I-72, decisions §38).
            var primaryMate = DynamicDerivedPostGeometry.PrimaryMate(system, catalog, postId);
            var grouped = new Dictionary<(string ProfileId, double Length, double Peralte), int>();
            foreach (var front in system.Fronts.Where(front => front != null))
            {
                var supportCount = DynamicIntermediateBeamGeometry.Supports(system, primaryMate, front).Count;
                for (var level = 1; level <= DynamicFrontActivation.EffectiveLoadLevels(front); level++)
                {
                    var configuration = DynamicRackLevelGeometry.At(system, front, level);
                    var key = (
                        string.IsNullOrWhiteSpace(configuration.IntermediateBeamCatalogId)
                            ? DynamicRackDefaults.IntermediateBeamCatalogId
                            : configuration.IntermediateBeamCatalogId,
                        Round(front.BeamLength),
                        Round(configuration.IntermediateBeamDepth));
                    grouped[key] = grouped.TryGetValue(key, out var quantity)
                        ? quantity + supportCount
                        : supportCount;
                }
            }

            foreach (var group in grouped
                         .OrderBy(item => item.Key.ProfileId, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(item => item.Key.Length)
                         .ThenBy(item => item.Key.Peralte))
            {
                var profile = catalog?.BeamProfiles?.FirstOrDefault(entry => string.Equals(
                    entry?.Id,
                    group.Key.ProfileId,
                    StringComparison.OrdinalIgnoreCase));
                var description = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} · Peralte {1:0.##}\"",
                    profile?.Label ?? group.Key.ProfileId,
                    group.Key.Peralte);
                components.Add(new BomComponent
                {
                    Category = IntermediateBeam,
                    ProfileId = group.Key.ProfileId,
                    Description = description,
                    Length = group.Key.Length,
                    Quantity = group.Value,
                    Pieces = new List<BomLine>
                    {
                        Piece(IntermediateBeam, group.Key.ProfileId, description, group.Key.Length, 1)
                    }
                });
            }
        }

        // What the bed of a front adds to its line of the BOM (step 3 of Dinámico): empty for a bed as before, so its line does not change.
        private static string BedText(DynamicRackFront front, RackCatalog catalog)
        {
            var text = string.Empty;
            if (!string.IsNullOrWhiteSpace(front.RollerId) && !string.Equals(front.RollerId, RackCad.Domain.Systems.FlowBed.FlowBedDefaults.RollerId, StringComparison.OrdinalIgnoreCase))
                text += " · rodillo " + RollerName(front.RollerId, catalog);
            if (DynamicBedRules.OwnPitch(front, catalog) is double pitch) // I-74 Lote 16: the one of its roller is not said, whoever wrote it
                text += string.Format(CultureInfo.InvariantCulture, " · paso {0:0.##}\"", pitch);
            if (front.BrakeEveryRollers.HasValue && front.BrakeEveryRollers.Value > 0)
                text += " · freno cada " + front.BrakeEveryRollers.Value.ToString(CultureInfo.InvariantCulture) + " rodillos";
            return text;
        }

        // The roller by its diameter, as the editor writes it («rodillo 2.5"»); its catalog id when the catalog does not have it.
        private static string RollerName(string rollerId, RackCatalog catalog)
        {
            var roller = catalog?.FlowBedProfiles?.FirstOrDefault(p => p != null && string.Equals(p.Id, rollerId, StringComparison.OrdinalIgnoreCase));
            return roller != null && roller.Diameter > 0.0
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.##}\"", roller.Diameter)
                : rollerId;
        }

        private static void AddBedComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog)
        {
            if (system.LoadBeamLevels.Count == 0)
            {
                return;
            }

            var beds = new Dictionary<(double Bfr, double Length, string Bed), int>();
            if (system.Fronts.Count > 0)
            {
                foreach (var front in system.Fronts.Where(front => front != null))
                {
                    var length = Round(DynamicFlowBedGeometry.ResolveBedLength(system, front));
                    for (var level = 1; level <= DynamicFrontActivation.EffectiveLoadLevels(front); level++)
                    {
                        var configuration = DynamicRackLevelGeometry.At(system, front, level);
                        var key = (Round(configuration.Bfr), length, BedText(front, catalog));
                        beds[key] = beds.TryGetValue(key, out var current)
                            ? current + Math.Max(1, front.PalletCount)
                            : Math.Max(1, front.PalletCount);
                    }
                }
            }
            else
            {
                beds[(Round(DynamicFrontGeometry.Bfr(system.Pallet?.Front ?? 0.0)), Round(DynamicFlowBedGeometry.ResolveBedLength(system)), string.Empty)] =
                    system.LoadBeamLevels.Count * DynamicRackDefaults.DefaultPalletsWide;
            }

            foreach (var group in beds.OrderBy(item => item.Key.Bfr).ThenBy(item => item.Key.Length).ThenBy(item => item.Key.Bed, StringComparer.Ordinal))
            {
                components.Add(new BomComponent
                {
                    Category = Cama,
                    ProfileId = string.Empty,
                    Description = string.Format(CultureInfo.InvariantCulture, "{0} · BFR {1:0.##}\"", Cama, group.Key.Bfr) + group.Key.Bed,
                    Length = group.Key.Length,
                    Quantity = group.Value,
                    Pieces = new List<BomLine>()
                });
            }
        }

        private static BomLine Piece(
            string category,
            string profileId,
            string description,
            double length,
            int quantity)
            => new BomLine
            {
                Category = category,
                ProfileId = profileId,
                Description = description,
                Length = length,
                Quantity = quantity
            };

        private static double Round(double value)
            => Math.Round(value, 4);

        private static void AddSafetyComponents(
            ICollection<BomComponent> components,
            DynamicRackSystem system,
            RackCatalog catalog)
        {
            if (catalog == null)
            {
                return;
            }

            var layout = DynamicFrontGeometry.Compute(system, catalog);
            var plateId = DynamicFrontGeometry.PlateId(system, catalog);
            var safetyBuilder = new DynamicSafetyMultiViewBuilder();

            // Planta is authoritative for post-base protection: one lateral spans the complete flow and therefore
            // replaces BOTH endpoint boots at its transverse post line. Counting the two frontal projections would
            // incorrectly retain the boot at the opposite cut. Desviadores remain authoritative in both frontal cuts
            // because planta deliberately collapses their repeated load levels to one visible reference.
            var planta = new List<HeaderBlockInstance>();
            safetyBuilder.AppendPlanta(planta, system, catalog, layout, plateId);
            var frontales = new List<HeaderBlockInstance>();
            safetyBuilder.AppendFrontal(frontales, system, catalog, layout, plateId, DynamicRackEnd.Exit);
            safetyBuilder.AppendFrontal(frontales, system, catalog, layout, plateId, DynamicRackEnd.Entrance);

            var drawn = planta
                .Where(instance => IsSafetyType(instance, catalog, SelectiveSafetyDefaults.BotaType)
                                   || IsSafetyType(instance, catalog, SelectiveSafetyDefaults.LateralType)
                                   || IsSafetyType(instance, catalog, SelectiveSafetyDefaults.DefensaType))
                .Concat(frontales.Where(instance => IsSafetyType(
                                                    instance,
                                                    catalog,
                                                    SelectiveSafetyDefaults.DesviadorType)
                                                || IsSafetyType(
                                                    instance,
                                                    catalog,
                                                    SelectiveSafetyDefaults.GuiaType)))
                .Select(instance => (
                    instance.PieceId,
                    DrawnLength: instance.DynamicParameters.TryGetValue(SelectiveRackDefaults.LengthParam, out var value)
                        ? value
                        : 0.0));

            foreach (var component in SafetyComponents(drawn, catalog))
            {
                components.Add(component);
            }
        }

        /// <summary>
        /// The safety pieces as lines of a BOM: one per piece and drawn length; a lateral guard is made longer than it is drawn. Shared with
        /// the picking tower (I-79), which places its own.
        /// </summary>
        internal static IEnumerable<BomComponent> SafetyComponents(IEnumerable<(string PieceId, double DrawnLength)> pieces, RackCatalog catalog)
        {
            foreach (var group in pieces.GroupBy(item => (item.PieceId, Length: System.Math.Round(item.DrawnLength, 4))))
            {
                var element = catalog?.SafetyElements?.FirstOrDefault(entry => string.Equals(
                    entry?.Id,
                    group.Key.PieceId,
                    System.StringComparison.OrdinalIgnoreCase));
                var length = group.Key.Length;
                if (element != null
                    && SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.LateralType))
                {
                    length += SelectiveSafetyPlacement.LateralLengthAllowance;
                }

                var label = element?.Label ?? group.Key.PieceId;
                yield return new BomComponent
                {
                    Category = SelectiveBomBuilder.Safety,
                    ProfileId = group.Key.PieceId,
                    Description = label,
                    Length = length,
                    Quantity = group.Count(),
                    Pieces = new List<BomLine>
                    {
                        new BomLine
                        {
                            Category = SelectiveBomBuilder.Safety,
                            ProfileId = group.Key.PieceId,
                            Description = label,
                            Length = length,
                            Quantity = 1
                        }
                    }
                };
            }
        }

        private static bool IsSafetyType(
            HeaderBlockInstance instance,
            RackCatalog catalog,
            string type)
        {
            if (instance == null
                || instance.Role != HeaderBlockRole.Safety
                || string.IsNullOrWhiteSpace(instance.PieceId))
            {
                return false;
            }

            var element = catalog.SafetyElements.FirstOrDefault(entry => string.Equals(
                entry?.Id,
                instance.PieceId,
                StringComparison.OrdinalIgnoreCase));
            return element != null && SelectiveSafetyDefaults.IsType(element.Type, type);
        }
    }
}
