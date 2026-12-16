using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Version-tolerant dynamic-design DTO. Legacy files contain only the resolved-system fields; nullable design
    /// inputs fall back to the historical UI defaults. Positions and physical members are always rebuilt on load.
    /// </summary>
    public sealed class DynamicRackSystemDocument
    {
        public double PalletFront { get; set; }
        public double PalletDepth { get; set; }
        public double PalletHeight { get; set; }
        public double PalletWeight { get; set; }
        public string PalletWeightUnit { get; set; } = "kg";
        public int PalletsDeep { get; set; }
        public int? LoadLevels { get; set; }
        public double? FirstLevelHeight { get; set; }

        /// <summary>
        /// I-42 — desde donde se mide <see cref="FirstLevelHeight"/>. ADITIVO y ANULABLE: ausente significa la
        /// lectura HISTORICA, que es lo que trae todo documento anterior, asi que ninguno cambia la elevacion de su
        /// primer nivel. Solo un documento guardado con la semantica nueva lo escribe.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? FirstLevelDatum { get; set; }
        public double? BeamDepth { get; set; }
        public List<double> IntermediateBeamDepths { get; set; }
        public double? PalletTolerance { get; set; }
        public string InOutBeamCatalogId { get; set; }
        public string HeaderPostCatalogId { get; set; }
        /// <summary>
        /// The construction of every cabecera that has none of its own. ABSENT means formed, which is what every
        /// document before I-72 says; present, the wrapper that carries this document is on the structural line
        /// (ADR-0054). This document has no version of its own: its wrapper answers for it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FrameConstruction? HeaderConstruction { get; set; }

        /// <summary>
        /// I-76: the cabecera template of the drawing that the calculated cabeceras of the rack take, the rack's own copy. Absent in every
        /// document before I-76, and absent means what it always meant: the calculated cabeceras.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DrawingCabeceraTemplateDocument CabeceraTemplate { get; set; }

        public double? PostPeralte { get; set; }
        public int? SeparatorCountOverride { get; set; }
        public double? SeparatorSpacingOverride { get; set; }
        public bool DerivedPostReinforced { get; set; } = true;
        public double? DerivedPostReinforcementHeight { get; set; }

        /// <summary>I-40: altura del poste derivado. Nullable y AUSENTE en documentos anteriores, donde su
        /// significado es exactamente el de siempre: el poste derivado hereda la altura de la cabecera.</summary>
        public double? DerivedPostHeight { get; set; }

        /// <summary>
        /// I-40: configuraciones de cabecera por LINEA fisica. AUSENTE en todo documento anterior, y ausente
        /// significa exactamente lo de siempre: cada linea usa la configuracion del modulo. El formato solo CRECE
        /// con un arreglo opcional; nada existente cambia de forma ni de significado.
        /// </summary>
        public List<DynamicHeaderLineOverrideDocument> HeaderLineOverrides { get; set; }

        /// <summary>I-40: alturas de poste derivado por linea. AUSENTE en todo documento anterior, y ausente
        /// significa que cada linea usa la altura del rack, que es lo de siempre.</summary>
        public List<DynamicDerivedPostLineOverrideDocument> DerivedPostLineOverrides { get; set; }
        public double? ManualHeaderHeightOverride { get; set; }
        public bool? NumberFronts { get; set; }
        public bool? NumberLevels { get; set; }
        public bool? DrawRackName { get; set; }
        public double? AnnotationScale { get; set; }
        public int? Dimensions { get; set; }

        /// <summary>
        /// I-50 (ADR-0035, C-11): en qué tipos de vista se dibujan las cotas. ADITIVO y ANULABLE: ausente o null es el
        /// legacy exacto y no se escribe —el store no ignora nulos de forma global—, así que un rack que no la usa
        /// conserva su JSON byte a byte. Cualquier <c>int</c> (Int32) presente se conserva EXACTO en los cuatro mapeos:
        /// sin máscara, sin validar bits y sin convertirlo nunca en null.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? DimensionViews { get; set; }

        public string DimensionStyle { get; set; }
        public List<SafetySelectionDocument> SafetySelections { get; set; }
        public List<DynamicRackFrontDocument> Fronts { get; set; }
        public List<DynamicRackModuleDocument> Modules { get; set; } = new List<DynamicRackModuleDocument>();

        /// <summary>
        /// I-74 Lote 15 (ADR-0064): the fields of the rack governed by a project variable, by the identity of the property. Absent in every rack
        /// with no variables. The numbers beside it are already the ones these links give. With it present, the wrapper is on the line of the
        /// links (<see cref="LinkedSystemSchema"/>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, SelectivePropertyValueDocument> PropertyValues { get; set; }

        /// <summary>
        /// Only in a design of the LIBRARY (I-74 Lote 16, ADR-0057 carried to the Dinámico): the formula of each of its links as it is typed, by
        /// the token of its field. A drawing never has it: there the links are <see cref="PropertyValues"/>.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string> TemplateFormulas { get; set; }

        /// <summary>What a newer build wrote here and this one does not know: it is kept (ADR-0064 §3).</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>True when the rack has a field governed by a variable. A method, not a property: a property would be serialized.</summary>
        public bool CarriesLinks() => PropertyValues != null && PropertyValues.Count > 0;

        public static DynamicRackSystemDocument From(DynamicRackSystem system)
        {
            var postId = system?.Modules?.FirstOrDefault(m => m.IsHeader)?.AssociatedFrameConfiguration?.LeftPost?.PostCatalogId;
            var document = new DynamicRackSystemDocument
            {
                PalletFront = system.Pallet?.Front ?? 0.0,
                PalletDepth = system.Pallet?.Depth ?? 0.0,
                PalletHeight = system.Pallet?.Height ?? 0.0,
                PalletWeight = system.Pallet?.Weight ?? 0.0,
                PalletWeightUnit = system.Pallet?.WeightUnit ?? "kg",
                PalletsDeep = system.PalletsDeep,
                LoadLevels = system.LoadBeamLevels.Count > 0
                    ? system.LoadBeamLevels.Count
                    : system.Fronts.Where(front => front != null)
                        .Select(front => front.LoadLevels)
                        .DefaultIfEmpty(DynamicRackDefaults.DefaultLoadLevels)
                        .Max(),
                FirstLevelHeight = DynamicRackDefaults.DefaultFirstLevelHeight,
                BeamDepth = system.InOutBeamDepth > 0.0 ? system.InOutBeamDepth : DynamicRackDefaults.DefaultBeamDepth,
                IntermediateBeamDepths = system.IntermediateBeamDepths.Where(value => value > 0.0).ToList(),
                PalletTolerance = system.PalletTolerance > 0.0
                    ? system.PalletTolerance
                    : DynamicRackDefaults.DefaultPalletTolerance,
                InOutBeamCatalogId = string.IsNullOrWhiteSpace(system.InOutBeamCatalogId)
                    ? DynamicRackDefaults.InOutBeamCatalogId
                    : system.InOutBeamCatalogId,
                HeaderPostCatalogId = postId,
                HeaderConstruction = system.HeaderConstruction == FrameConstruction.Formed ? null : system.HeaderConstruction,
                CabeceraTemplate = DrawingCabeceraTemplateDocument.From(system.CabeceraTemplate),
                PostPeralte = system.PostPeralte > 0.0
                    ? system.PostPeralte
                    : system.Modules.FirstOrDefault(module => module.IsHeader
                        && module.AssociatedFrameConfiguration?.PostPeralte > 0.0)?
                        .AssociatedFrameConfiguration.PostPeralte,
                SeparatorCountOverride = system.SeparatorCountOverride,
                SeparatorSpacingOverride = system.SeparatorSpacingOverride,
                DerivedPostReinforced = system.DerivedPostReinforced,
                DerivedPostReinforcementHeight = system.DerivedPostReinforcementHeight,
                DerivedPostHeight = system.DerivedPostHeight,
                HeaderLineOverrides = DynamicHeaderLineOverrideDocument.From(system.HeaderLineOverrides),
                DerivedPostLineOverrides = DynamicDerivedPostLineOverrideDocument.From(system.DerivedPostLineOverrides),
                ManualHeaderHeightOverride = system.ManualHeaderHeightOverride,
                NumberFronts = system.NumberFronts,
                NumberLevels = system.NumberLevels,
                DrawRackName = system.DrawRackName,
                AnnotationScale = system.AnnotationScale,
                Dimensions = (int)system.Dimensions,
                DimensionViews = (int?)system.DimensionViews, // I-50 C-11: el int exacto; null no se escribe
                DimensionStyle = system.DimensionStyle,
                SafetySelections = system.SafetySelections.Where(s => s != null).Select(SafetySelectionDocument.From).ToList()
            };

            document.Fronts = system.Fronts
                .Where(front => front != null)
                .Select(DynamicRackFrontDocument.From)
                .ToList();

            foreach (var module in system.Modules)
            {
                document.Modules.Add(DynamicRackModuleDocument.From(module));
            }

            return document;
        }

        public static DynamicRackSystemDocument From(DynamicRackDesign design)
        {
            var document = new DynamicRackSystemDocument
            {
                PalletFront = design.Pallet?.Front ?? 0.0,
                PalletDepth = design.Pallet?.Depth ?? 0.0,
                PalletHeight = design.Pallet?.Height ?? 0.0,
                PalletWeight = design.Pallet?.Weight ?? 0.0,
                PalletWeightUnit = design.Pallet?.WeightUnit ?? "kg",
                PalletsDeep = design.PalletsDeep,
                LoadLevels = design.LoadLevels,
                FirstLevelHeight = design.FirstLevelHeight,
                FirstLevelDatum = design.FirstLevelDatum,
                BeamDepth = design.BeamDepth,
                IntermediateBeamDepths = design.IntermediateBeamDepths.Where(value => value > 0.0).ToList(),
                PalletTolerance = design.PalletTolerance,
                InOutBeamCatalogId = design.InOutBeamCatalogId,
                HeaderPostCatalogId = design.HeaderPostCatalogId,
                HeaderConstruction = design.HeaderConstruction == FrameConstruction.Formed ? null : design.HeaderConstruction,
                CabeceraTemplate = DrawingCabeceraTemplateDocument.From(design.CabeceraTemplate),
                PostPeralte = design.PostPeralte > 0.0 ? design.PostPeralte : (double?)null,
                SeparatorCountOverride = design.SeparatorCountOverride,
                SeparatorSpacingOverride = design.SeparatorSpacingOverride,
                DerivedPostReinforced = design.DerivedPostReinforced,
                DerivedPostReinforcementHeight = design.DerivedPostReinforcementHeight,
                DerivedPostHeight = design.DerivedPostHeight,
                HeaderLineOverrides = DynamicHeaderLineOverrideDocument.From(design.HeaderLineOverrides),
                DerivedPostLineOverrides = DynamicDerivedPostLineOverrideDocument.From(design.DerivedPostLineOverrides),
                ManualHeaderHeightOverride = design.ManualHeaderHeightOverride,
                NumberFronts = design.NumberFronts,
                NumberLevels = design.NumberLevels,
                DrawRackName = design.DrawRackName,
                AnnotationScale = design.AnnotationScale,
                Dimensions = (int)design.Dimensions,
                DimensionViews = (int?)design.DimensionViews, // I-50 C-11: el int exacto; null no se escribe
                DimensionStyle = design.DimensionStyle,
                PropertyValues = ValueLinksJson.ToDocument(design.ValueLinks),
                SafetySelections = design.SafetySelections.Where(s => s != null).Select(SafetySelectionDocument.From).ToList()
            };

            document.Fronts = design.Fronts
                .Where(front => front != null)
                .Select(front =>
                {
                    var saved = DynamicRackFrontDocument.From(front);
                    saved.Bfr = DynamicFrontGeometry.Bfr(design.Pallet?.Front ?? 0.0);
                    return saved;
                })
                .ToList();

            foreach (var module in design.Modules)
            {
                document.Modules.Add(DynamicRackModuleDocument.From(module));
            }

            return document;
        }

        /// <summary>
        /// True when the rack is of structural bolted cabeceras (ADR-0054). The nested cabeceras are looked at too,
        /// so a document that mixes types -- which the read refuses (I-72 A-8) -- is never taken for a formed rack.
        /// A method, not a property: a property would be serialized.
        /// </summary>
        public bool CarriesStructuralCabeceras()
            => HeaderConstruction.HasValue
               || (Modules?.Any(module => module?.Header?.IsStructural() == true) ?? false)
               || (HeaderLineOverrides?.Any(line => line?.Header?.IsStructural() == true) ?? false)
               || CabeceraTemplate?.Cabecera?.IsStructural() == true;

        // The cabeceras the USER owns: the one of a module that is not the calculated one, the one of a line, and the template of the rack
        // (I-76). The stored cabecera of a calculated module is not an authority: the resolver builds it again with the type of the rack.
        private IEnumerable<RackFrameProjectDocument> CustomCabeceras()
            => (Modules ?? Enumerable.Empty<DynamicRackModuleDocument>())
                .Where(module => module?.Header != null && !(module.UseCalculatedHeaderConfiguration ?? false))
                .Select(module => module.Header)
                .Concat((HeaderLineOverrides ?? Enumerable.Empty<DynamicHeaderLineOverrideDocument>())
                    .Where(line => line?.Header != null).Select(line => line.Header))
                .Concat(CabeceraTemplate?.Cabecera == null ? Enumerable.Empty<RackFrameProjectDocument>() : new[] { CabeceraTemplate.Cabecera });

        /// <summary>
        /// <paramref name="allowStructural"/> is what the WRAPPER says (<see cref="StructuralSystemSchema.Admits"/>).
        /// The default refuses structural content with its reason, so a read that forgets to ask fails closed.
        /// </summary>
        public DynamicRackDesign ToDesign(bool allowStructural = false)
        {
            StructuralSystemSchema.CheckConstruction(HeaderConstruction, allowStructural);
            StructuralSystemSchema.CheckOneType(HeaderConstruction, allowStructural, CustomCabeceras());
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(
                    PalletFront,
                    PalletDepth,
                    PalletHeight,
                    PalletWeight,
                    string.IsNullOrWhiteSpace(PalletWeightUnit) ? "kg" : PalletWeightUnit),
                PalletsDeep = PalletsDeep,
                LoadLevels = LoadLevels ?? DynamicRackDefaults.DefaultLoadLevels,
                FirstLevelHeight = FirstLevelHeight ?? DynamicRackDefaults.DefaultFirstLevelHeight,
                FirstLevelDatum = FirstLevelDatum,
                BeamDepth = BeamDepth ?? DynamicRackDefaults.LegacyDefaultBeamDepth,
                PalletTolerance = PalletTolerance ?? DynamicRackDefaults.DefaultPalletTolerance,
                InOutBeamCatalogId = string.IsNullOrWhiteSpace(InOutBeamCatalogId)
                    ? DynamicRackDefaults.InOutBeamCatalogId
                    : InOutBeamCatalogId,
                HeaderPostCatalogId = HeaderPostCatalogId,
                PostPeralte = PostPeralte ?? 0.0,
                SeparatorCountOverride = SeparatorCountOverride,
                SeparatorSpacingOverride = SeparatorSpacingOverride,
                DerivedPostReinforced = DerivedPostReinforced,
                DerivedPostReinforcementHeight = DerivedPostReinforcementHeight,
                DerivedPostHeight = DerivedPostHeight,
                ManualHeaderHeightOverride = ManualHeaderHeightOverride,
                HeaderConstruction = HeaderConstruction ?? FrameConstruction.Formed,
                CabeceraTemplate = CabeceraTemplate?.ToDomain(allowStructural),
                NumberFronts = NumberFronts ?? false,
                NumberLevels = NumberLevels ?? false,
                DrawRackName = DrawRackName ?? false,
                AnnotationScale = AnnotationScale.HasValue && AnnotationScale.Value > 0.0 ? AnnotationScale.Value : 1.0,
                Dimensions = ValidDimensions(Dimensions),
                DimensionViews = (DimensionViewVisibility?)DimensionViews, // I-50 C-11: cast crudo, sin máscara ni validación
                DimensionStyle = DimensionStyle
            };


            foreach (var line in HeaderLineOverrides ?? Enumerable.Empty<DynamicHeaderLineOverrideDocument>())
            {
                var restored = line?.ToDomain(allowStructural);
                if (restored?.Header != null)
                {
                    design.HeaderLineOverrides.Add(restored);
                }
            }

            foreach (var derived in DerivedPostLineOverrides ?? Enumerable.Empty<DynamicDerivedPostLineOverrideDocument>())
            {
                if (derived != null && derived.Height > 0.0)
                {
                    design.DerivedPostLineOverrides.Add(derived.ToDomain());
                }
            }

            foreach (var module in Modules ?? Enumerable.Empty<DynamicRackModuleDocument>())
            {
                design.Modules.Add(module.ToDesign(allowStructural));
            }

            foreach (var peralte in IntermediateBeamDepths ?? Enumerable.Empty<double>())
            {
                if (peralte > 0.0)
                {
                    design.IntermediateBeamDepths.Add(peralte);
                }
            }

            foreach (var front in Fronts ?? Enumerable.Empty<DynamicRackFrontDocument>())
            {
                if (front != null)
                {
                    design.Fronts.Add(front.ToDesign(design.LoadLevels, design.PalletsDeep));
                }
            }

            if (design.Fronts.Count == 0)
            {
                design.Fronts.Add(new DynamicRackFrontDesign
                {
                    PalletCount = DynamicRackDefaults.DefaultPalletsWide
                });
            }

            // El estado Activo/En blanco se carga VERBATIM (I-33). Un documento con TODOS los frentes en blanco no se
            // arregla en silencio aqui: lo rechaza la validacion canonica (RackDesignValidation / el resolver) con
            // error visible. Un documento legacy no trae la bandera, asi que sus frentes cargan todos activos.

            foreach (var safety in SafetySelections ?? Enumerable.Empty<SafetySelectionDocument>())
            {
                if (safety != null && !string.IsNullOrWhiteSpace(safety.ElementId))
                {
                    design.SafetySelections.Add(safety.ToDomain());
                }
            }

            ValueLinksJson.Put(design.ValueLinks, PropertyValues);
            return design;
        }

        /// <summary>See <see cref="ToDesign"/> for <paramref name="allowStructural"/>.</summary>
        public DynamicRackSystem ToDomain(bool allowStructural = false)
        {
            StructuralSystemSchema.CheckConstruction(HeaderConstruction, allowStructural);
            StructuralSystemSchema.CheckOneType(HeaderConstruction, allowStructural, CustomCabeceras());
            var system = new DynamicRackSystem
            {
                Kind = RackSystemKind.PalletFlow,
                Pallet = new PalletSpecification(
                    PalletFront,
                    PalletDepth,
                    PalletHeight,
                    PalletWeight,
                    string.IsNullOrWhiteSpace(PalletWeightUnit) ? "kg" : PalletWeightUnit),
                PalletsDeep = PalletsDeep,
                PostPeralte = PostPeralte ?? 0.0,
                InOutBeamCatalogId = string.IsNullOrWhiteSpace(InOutBeamCatalogId)
                    ? DynamicRackDefaults.InOutBeamCatalogId
                    : InOutBeamCatalogId,
                InOutBeamDepth = BeamDepth ?? DynamicRackDefaults.LegacyDefaultBeamDepth,
                PalletTolerance = PalletTolerance ?? DynamicRackDefaults.DefaultPalletTolerance,
                SeparatorCountOverride = SeparatorCountOverride,
                SeparatorSpacingOverride = SeparatorSpacingOverride,
                DerivedPostReinforced = DerivedPostReinforced,
                DerivedPostReinforcementHeight = DerivedPostReinforcementHeight,
                DerivedPostHeight = DerivedPostHeight,
                ManualHeaderHeightOverride = ManualHeaderHeightOverride,
                HeaderConstruction = HeaderConstruction ?? FrameConstruction.Formed,
                CabeceraTemplate = CabeceraTemplate?.ToDomain(allowStructural),
                NumberFronts = NumberFronts ?? false,
                NumberLevels = NumberLevels ?? false,
                DrawRackName = DrawRackName ?? false,
                AnnotationScale = AnnotationScale.HasValue && AnnotationScale.Value > 0.0 ? AnnotationScale.Value : 1.0,
                Dimensions = ValidDimensions(Dimensions),
                DimensionViews = (DimensionViewVisibility?)DimensionViews, // I-50 C-11: cast crudo, sin máscara ni validación
                DimensionStyle = DimensionStyle
            };


            foreach (var line in HeaderLineOverrides ?? Enumerable.Empty<DynamicHeaderLineOverrideDocument>())
            {
                var restored = line?.ToDomain(allowStructural);
                if (restored?.Header != null)
                {
                    system.HeaderLineOverrides.Add(restored);
                }
            }

            foreach (var derived in DerivedPostLineOverrides ?? Enumerable.Empty<DynamicDerivedPostLineOverrideDocument>())
            {
                if (derived != null && derived.Height > 0.0)
                {
                    system.DerivedPostLineOverrides.Add(derived.ToDomain());
                }
            }

            foreach (var module in Modules ?? Enumerable.Empty<DynamicRackModuleDocument>())
            {
                system.Modules.Add(module.ToDomain(allowStructural));
            }

            if (system.PostPeralte <= 0.0)
            {
                system.PostPeralte = system.Modules
                    .Where(module => module.IsHeader && module.AssociatedFrameConfiguration?.PostPeralte > 0.0)
                    .Select(module => module.AssociatedFrameConfiguration.PostPeralte)
                    .FirstOrDefault();
            }

            foreach (var peralte in IntermediateBeamDepths ?? Enumerable.Empty<double>())
            {
                if (peralte > 0.0)
                {
                    system.IntermediateBeamDepths.Add(peralte);
                }
            }

            foreach (var front in Fronts ?? Enumerable.Empty<DynamicRackFrontDocument>())
            {
                if (front != null)
                {
                    var resolved = front.ToDomain(
                        PalletFront,
                        PalletDepth,
                        PalletHeight,
                        PalletWeight,
                        PalletWeightUnit,
                        system.PalletTolerance,
                        FirstLevelHeight ?? DynamicRackDefaults.DefaultFirstLevelHeight,
                        system.InOutBeamCatalogId,
                        system.InOutBeamDepth,
                        LoadLevels ?? DynamicRackDefaults.DefaultLoadLevels,
                        PalletsDeep);
                    if (resolved.IntermediateBeamDepths.Count == 0)
                    {
                        foreach (var peralte in system.IntermediateBeamDepths.Take(resolved.LoadLevels))
                        {
                            resolved.IntermediateBeamDepths.Add(peralte);
                        }
                    }
                    resolved.Index = system.Fronts.Count;
                    system.Fronts.Add(resolved);
                }
            }

            if (system.Fronts.Count == 0)
            {
                var legacy = DynamicRackFrontDocument.Legacy(
                    PalletFront,
                    system.PalletTolerance,
                    LoadLevels ?? DynamicRackDefaults.DefaultLoadLevels,
                    PalletsDeep);
                foreach (var peralte in system.IntermediateBeamDepths.Take(legacy.LoadLevels))
                {
                    legacy.IntermediateBeamDepths.Add(peralte);
                }
                legacy.Index = 0;
                system.Fronts.Add(legacy);
            }

            // Igual que el limite del diseno: el estado se carga verbatim y el rechazo de un rack todo en blanco es de
            // la validacion canonica, no de una guarda propia de este DTO (I-33).

            foreach (var safety in SafetySelections ?? Enumerable.Empty<SafetySelectionDocument>())
            {
                if (safety != null && !string.IsNullOrWhiteSpace(safety.ElementId))
                {
                    system.SafetySelections.Add(safety.ToDomain());
                }
            }

            system.RecalculatePositions();
            var depthLayout = DynamicDepthGeometry.Resolve(system);
            system.PalletsDeep = depthLayout.TotalPositions;
            system.BaseDepthStartPosition = depthLayout.BaseRange.StartPosition;
            system.BasePalletsDeep = depthLayout.BaseRange.PalletsDeep;
            DynamicDepthGeometry.ResolveCoordinates(system);
            return system;
        }

        private static DimensionDetail ValidDimensions(int? value)
            => value.HasValue && value.Value >= (int)DimensionDetail.None && value.Value <= (int)DimensionDetail.Detailed
                ? (DimensionDetail)value.Value
                : DimensionDetail.None;
    }

    public sealed class DynamicRackFrontDocument
    {
        /// <summary>
        /// Nullable so a document written before I-33 — which has no notion of a blank front — loads every front
        /// ACTIVE. Only an explicit <c>false</c> marks a blank front, and every other member of this document keeps
        /// being written, so the DORMANT configuration survives the round trip and the front reactivates intact.
        /// <para>
        /// It is omitted from the wire when the front is active (the stores do NOT ignore nulls globally), so a rack
        /// without blank fronts serializes exactly as it did before I-33.
        /// </para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsActive { get; set; }

        public int PalletCount { get; set; } = DynamicRackDefaults.DefaultPalletsWide;
        public int? LoadLevels { get; set; }
        public int? PalletsDeep { get; set; }
        public int? DepthStartPosition { get; set; }
        public double? BeamLengthOverride { get; set; }
        public double? FirstLevelHeight { get; set; }
        public double? Bfr { get; set; }
        public List<double> IntermediateBeamDepths { get; set; }
        public List<DynamicRackLevelDocument> Levels { get; set; }

        /// <summary>The bed and the slope of the front (step 3 of Dinámico); omitted when empty, so older racks serialize as before.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string RollerId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? RollerPitch { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? BrakeEveryRollers { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? SlopePerFoot { get; set; }

        public static DynamicRackFrontDocument From(DynamicRackFrontDesign front)
            => new DynamicRackFrontDocument
            {
                IsActive = front.IsActive ? (bool?)null : false,
                PalletCount = front.PalletCount,
                LoadLevels = front.LoadLevels,
                PalletsDeep = front.PalletsDeep,
                DepthStartPosition = front.DepthStartPosition,
                BeamLengthOverride = front.BeamLengthOverride,
                FirstLevelHeight = front.FirstLevelHeight,
                RollerId = string.IsNullOrWhiteSpace(front.RollerId) ? null : front.RollerId,
                RollerPitch = front.RollerPitch,
                BrakeEveryRollers = front.BrakeEveryRollers,
                SlopePerFoot = front.SlopePerFoot,
                IntermediateBeamDepths = front.IntermediateBeamDepths.Where(value => value > 0.0).ToList(),
                Levels = front.Levels.Where(level => level != null).Select(DynamicRackLevelDocument.From).ToList()
            };

        public static DynamicRackFrontDocument From(DynamicRackFront front)
            => new DynamicRackFrontDocument
            {
                IsActive = front.IsActive ? (bool?)null : false,
                PalletCount = front.PalletCount,
                LoadLevels = front.LoadLevels,
                PalletsDeep = front.PalletsDeep,
                DepthStartPosition = front.DepthStartPosition,
                BeamLengthOverride = front.BeamLengthOverride,
                FirstLevelHeight = front.FirstLevelHeight,
                RollerId = string.IsNullOrWhiteSpace(front.RollerId) ? null : front.RollerId,
                RollerPitch = front.RollerPitch,
                BrakeEveryRollers = front.BrakeEveryRollers,
                SlopePerFoot = front.SlopePerFoot,
                Bfr = front.Bfr > 0.0 ? front.Bfr : (double?)null,
                IntermediateBeamDepths = front.IntermediateBeamDepths.Where(value => value > 0.0).ToList(),
                Levels = front.Levels.Where(level => level != null).Select(DynamicRackLevelDocument.From).ToList()
            };

        public DynamicRackFrontDesign ToDesign(int defaultLoadLevels, int defaultPalletsDeep)
        {
            var result = new DynamicRackFrontDesign
            {
                IsActive = IsActive ?? true,
                PalletCount = PalletCount > 0 ? PalletCount : DynamicRackDefaults.DefaultPalletsWide,
                LoadLevels = LoadLevels.HasValue && LoadLevels.Value > 0
                    ? LoadLevels.Value
                    : System.Math.Max(1, defaultLoadLevels),
                PalletsDeep = PalletsDeep.HasValue && PalletsDeep.Value >= 2
                    ? PalletsDeep.Value
                    : System.Math.Max(2, defaultPalletsDeep),
                DepthStartPosition = DepthStartPosition.HasValue && DepthStartPosition.Value > 0
                    ? DepthStartPosition.Value
                    : 1,
                BeamLengthOverride = BeamLengthOverride,
                RollerId = string.IsNullOrWhiteSpace(RollerId) ? null : RollerId,
                RollerPitch = RollerPitch.HasValue && RollerPitch.Value > 0.0 ? RollerPitch : null,
                BrakeEveryRollers = BrakeEveryRollers.HasValue && BrakeEveryRollers.Value > 0 ? BrakeEveryRollers : null,
                SlopePerFoot = SlopePerFoot.HasValue && SlopePerFoot.Value >= 0.0 ? SlopePerFoot : null,
                FirstLevelHeight = FirstLevelHeight
            };
            foreach (var peralte in IntermediateBeamDepths ?? Enumerable.Empty<double>())
            {
                if (peralte > 0.0)
                {
                    result.IntermediateBeamDepths.Add(peralte);
                }
            }

            foreach (var level in Levels ?? Enumerable.Empty<DynamicRackLevelDocument>())
            {
                if (level != null)
                {
                    result.Levels.Add(level.ToDesign());
                }
            }

            return result;
        }

        public DynamicRackFront ToDomain(
            double palletFront,
            double palletDepth,
            double palletHeight,
            double palletWeight,
            string palletWeightUnit,
            double tolerance,
            double defaultFirstLevelHeight,
            string defaultInOutBeamCatalogId,
            double defaultInOutBeamDepth,
            int defaultLoadLevels,
            int defaultPalletsDeep)
        {
            var count = PalletCount > 0 ? PalletCount : DynamicRackDefaults.DefaultPalletsWide;
            var result = new DynamicRackFront
            {
                IsActive = IsActive ?? true,
                PalletCount = count,
                LoadLevels = LoadLevels.HasValue && LoadLevels.Value > 0
                    ? LoadLevels.Value
                    : System.Math.Max(1, defaultLoadLevels),
                PalletsDeep = PalletsDeep.HasValue && PalletsDeep.Value >= 2
                    ? PalletsDeep.Value
                    : System.Math.Max(2, defaultPalletsDeep),
                DepthStartPosition = DepthStartPosition.HasValue && DepthStartPosition.Value > 0
                    ? DepthStartPosition.Value
                    : 1,
                BeamLengthOverride = BeamLengthOverride,
                FirstLevelHeight = FirstLevelHeight ?? defaultFirstLevelHeight,
                RollerId = string.IsNullOrWhiteSpace(RollerId) ? null : RollerId,
                RollerPitch = RollerPitch.HasValue && RollerPitch.Value > 0.0 ? RollerPitch : null,
                BrakeEveryRollers = BrakeEveryRollers.HasValue && BrakeEveryRollers.Value > 0 ? BrakeEveryRollers : null,
                SlopePerFoot = SlopePerFoot.HasValue && SlopePerFoot.Value >= 0.0 ? SlopePerFoot : null,
                Bfr = Bfr.HasValue && Bfr.Value > 0.0 ? Bfr.Value : DynamicFrontGeometry.Bfr(palletFront),
                BeamLength = BeamLengthOverride.HasValue && BeamLengthOverride.Value > 0.0
                    ? BeamLengthOverride.Value
                    : DynamicFrontGeometry.AutoBeamLength(palletFront, count, tolerance)
            };
            foreach (var peralte in IntermediateBeamDepths ?? Enumerable.Empty<double>())
            {
                if (peralte > 0.0)
                {
                    result.IntermediateBeamDepths.Add(peralte);
                }
            }

            var levelIndex = 0;
            foreach (var level in Levels ?? Enumerable.Empty<DynamicRackLevelDocument>())
            {
                if (level == null || levelIndex >= result.LoadLevels)
                {
                    continue;
                }

                result.Levels.Add(level.ToDomain(
                    levelIndex + 1,
                    palletFront,
                    palletDepth,
                    palletHeight,
                    palletWeight,
                    palletWeightUnit,
                    defaultInOutBeamCatalogId,
                    defaultInOutBeamDepth,
                    result.IntermediateBeamDepths.ElementAtOrDefault(levelIndex),
                    count,
                    tolerance));
                levelIndex++;
            }

            if (result.Levels.Count > 0)
            {
                result.Bfr = result.Levels.Max(level => level.Bfr);
                result.BeamLength = result.Levels.Max(level => level.BeamLength);
                result.IntermediateBeamDepths.Clear();
                foreach (var level in result.Levels)
                {
                    result.IntermediateBeamDepths.Add(level.IntermediateBeamDepth);
                }
            }

            return result;
        }

        public static DynamicRackFront Legacy(
            double palletFront,
            double tolerance,
            int defaultLoadLevels,
            int defaultPalletsDeep)
            => new DynamicRackFrontDocument().ToDomain(
                palletFront,
                0.0,
                0.0,
                0.0,
                "kg",
                tolerance,
                DynamicRackDefaults.DefaultFirstLevelHeight,
                DynamicRackDefaults.InOutBeamCatalogId,
                DynamicRackDefaults.LegacyDefaultBeamDepth,
                defaultLoadLevels,
                defaultPalletsDeep);
    }

    /// <summary>Version-tolerant editable values of one front x level cell.</summary>
    public sealed class DynamicRackLevelDocument
    {
        public double? PalletFront { get; set; }
        public double? PalletHeight { get; set; }
        public double? PalletWeight { get; set; }
        public double? ClearHeight { get; set; }
        public string InOutBeamCatalogId { get; set; }
        public double? InOutBeamDepth { get; set; }
        public double? BeamLengthOverride { get; set; }
        public string IntermediateBeamCatalogId { get; set; }
        public double? IntermediateBeamDepth { get; set; }

        public static DynamicRackLevelDocument From(DynamicRackLevelDesign level)
            => new DynamicRackLevelDocument
            {
                PalletFront = level.PalletFront,
                PalletHeight = level.PalletHeight,
                PalletWeight = level.PalletWeight,
                ClearHeight = level.ClearHeight,
                InOutBeamCatalogId = level.InOutBeamCatalogId,
                InOutBeamDepth = level.InOutBeamDepth,
                BeamLengthOverride = level.BeamLengthOverride,
                IntermediateBeamCatalogId = level.IntermediateBeamCatalogId,
                IntermediateBeamDepth = level.IntermediateBeamDepth
            };

        public static DynamicRackLevelDocument From(DynamicRackLevel level)
            => new DynamicRackLevelDocument
            {
                PalletFront = level.Pallet?.Front,
                PalletHeight = level.Pallet?.Height,
                PalletWeight = level.Pallet?.Weight,
                ClearHeight = level.ClearHeight,
                InOutBeamCatalogId = level.InOutBeamCatalogId,
                InOutBeamDepth = level.InOutBeamDepth,
                BeamLengthOverride = level.BeamLengthOverride,
                IntermediateBeamCatalogId = level.IntermediateBeamCatalogId,
                IntermediateBeamDepth = level.IntermediateBeamDepth
            };

        public DynamicRackLevelDesign ToDesign()
            => new DynamicRackLevelDesign
            {
                PalletFront = PalletFront,
                PalletHeight = PalletHeight,
                PalletWeight = PalletWeight,
                ClearHeight = ClearHeight,
                InOutBeamCatalogId = InOutBeamCatalogId,
                InOutBeamDepth = InOutBeamDepth,
                BeamLengthOverride = BeamLengthOverride,
                IntermediateBeamCatalogId = IntermediateBeamCatalogId,
                IntermediateBeamDepth = IntermediateBeamDepth
            };

        public DynamicRackLevel ToDomain(
            int levelNumber,
            double palletFront,
            double palletDepth,
            double palletHeight,
            double palletWeight,
            string palletWeightUnit,
            string defaultInOutBeamCatalogId,
            double defaultInOutBeamDepth,
            double defaultIntermediateBeamDepth,
            int palletCount,
            double tolerance)
        {
            var front = PalletFront.HasValue && PalletFront.Value > 0.0 ? PalletFront.Value : palletFront;
            var manual = BeamLengthOverride.HasValue && BeamLengthOverride.Value > 0.0 ? BeamLengthOverride : null;
            return new DynamicRackLevel
            {
                LevelNumber = levelNumber,
                Pallet = new PalletSpecification(
                    front,
                    palletDepth,
                    PalletHeight.HasValue && PalletHeight.Value > 0.0 ? PalletHeight.Value : palletHeight,
                    PalletWeight.HasValue && PalletWeight.Value >= 0.0 ? PalletWeight.Value : palletWeight,
                    string.IsNullOrWhiteSpace(palletWeightUnit) ? "kg" : palletWeightUnit),
                ClearHeight = ClearHeight.HasValue && ClearHeight.Value >= 0.0
                    ? ClearHeight.Value
                    : DynamicRackDefaults.DefaultClearHeight,
                InOutBeamCatalogId = string.IsNullOrWhiteSpace(InOutBeamCatalogId)
                    ? defaultInOutBeamCatalogId
                    : InOutBeamCatalogId,
                InOutBeamDepth = InOutBeamDepth.HasValue && InOutBeamDepth.Value > 0.0
                    ? InOutBeamDepth.Value
                    : defaultInOutBeamDepth,
                BeamLengthOverride = manual,
                Bfr = DynamicFrontGeometry.Bfr(front),
                BeamLength = manual ?? DynamicFrontGeometry.AutoBeamLength(front, palletCount, tolerance),
                IntermediateBeamCatalogId = string.IsNullOrWhiteSpace(IntermediateBeamCatalogId)
                    ? DynamicRackDefaults.IntermediateBeamCatalogId
                    : IntermediateBeamCatalogId,
                IntermediateBeamDepth = IntermediateBeamDepth.HasValue && IntermediateBeamDepth.Value > 0.0
                    ? IntermediateBeamDepth.Value
                    : defaultIntermediateBeamDepth > 0.0
                        ? defaultIntermediateBeamDepth
                        : DynamicRackDefaults.DefaultIntermediateBeamDepth
            };
        }
    }

    /// <summary>Persisted form of a per-LINE derived-post height (I-40).</summary>
    public sealed class DynamicDerivedPostLineOverrideDocument
    {
        public int PostIndex { get; set; }
        public double Height { get; set; }

        public static List<DynamicDerivedPostLineOverrideDocument> From(
            IEnumerable<DynamicDerivedPostLineOverride> overrides)
        {
            var result = new List<DynamicDerivedPostLineOverrideDocument>();
            foreach (var item in overrides ?? Enumerable.Empty<DynamicDerivedPostLineOverride>())
            {
                if (item != null && item.Height > 0.0)
                {
                    result.Add(new DynamicDerivedPostLineOverrideDocument
                    {
                        PostIndex = item.PostIndex,
                        Height = item.Height
                    });
                }
            }

            return result.Count == 0 ? null : result;
        }

        public DynamicDerivedPostLineOverride ToDomain()
            => new DynamicDerivedPostLineOverride { PostIndex = PostIndex, Height = Height };
    }

    /// <summary>Persisted form of a per-LINE cabecera configuration (I-40).</summary>
    public sealed class DynamicHeaderLineOverrideDocument
    {
        public int PostIndex { get; set; }
        public string ModuleId { get; set; }
        public RackFrameProjectDocument Header { get; set; }

        public static List<DynamicHeaderLineOverrideDocument> From(
            IEnumerable<DynamicHeaderLineOverride> overrides)
        {
            var result = new List<DynamicHeaderLineOverrideDocument>();
            foreach (var item in overrides ?? Enumerable.Empty<DynamicHeaderLineOverride>())
            {
                if (item?.Header == null || string.IsNullOrWhiteSpace(item.ModuleId))
                {
                    continue;   // an override with nothing to install is not an override
                }

                result.Add(new DynamicHeaderLineOverrideDocument
                {
                    PostIndex = item.PostIndex,
                    ModuleId = item.ModuleId,
                    Header = RackFrameProjectDocument.FromConfiguration(item.Header)
                });
            }

            return result.Count == 0 ? null : result;   // absent when empty: the document does not grow for nothing
        }

        public DynamicHeaderLineOverride ToDomain(bool allowStructural = false)
            => new DynamicHeaderLineOverride
            {
                PostIndex = PostIndex,
                ModuleId = ModuleId,
                Header = StructuralSystemSchema.ReadCabecera(Header, allowStructural)
            };
    }

    public sealed class DynamicRackModuleDocument
    {
        public string ModuleId { get; set; }
        public DynamicRackModuleKind Kind { get; set; }
        public double Length { get; set; }
        public bool IsCalculated { get; set; } = true;
        public bool IsManualOverride { get; set; }
        public bool? UseCalculatedHeaderConfiguration { get; set; }
        public string Notes { get; set; }
        public RackFrameProjectDocument Header { get; set; }

        public static DynamicRackModuleDocument From(DynamicRackModule module)
        {
            return new DynamicRackModuleDocument
            {
                ModuleId = module.ModuleId,
                Kind = module.Kind,
                Length = module.Length,
                IsCalculated = module.IsCalculated,
                IsManualOverride = module.IsManualOverride,
                UseCalculatedHeaderConfiguration = module.UseCalculatedHeaderConfiguration,
                Notes = module.Notes,
                Header = module.AssociatedFrameConfiguration == null
                    ? null
                    : RackFrameProjectDocument.FromConfiguration(module.AssociatedFrameConfiguration)
            };
        }

        public static DynamicRackModuleDocument From(DynamicRackModuleDesign module)
        {
            return new DynamicRackModuleDocument
            {
                ModuleId = module.ModuleId,
                Kind = module.Kind,
                Length = module.Length,
                IsCalculated = module.IsCalculated,
                IsManualOverride = module.IsManualOverride,
                UseCalculatedHeaderConfiguration = module.UseCalculatedHeaderConfiguration,
                Notes = module.Notes,
                Header = module.HeaderConfiguration == null
                    ? null
                    : RackFrameProjectDocument.FromConfiguration(module.HeaderConfiguration)
            };
        }

        public DynamicRackModule ToDomain(bool allowStructural = false)
        {
            return new DynamicRackModule
            {
                ModuleId = ModuleId,
                Kind = Kind,
                Length = Length,
                IsCalculated = IsCalculated,
                IsManualOverride = IsManualOverride,
                // Legacy documents had no provenance flag, and an advanced cabecera edit did not necessarily set
                // IsManualOverride. Preserve every persisted header as custom; the user can explicitly restore the
                // calculated preset. Separators have no Header and keep the harmless calculated default.
                // I-40 (ronda 3): SIN cabecera guardada la procedencia es CALCULADA, aunque el documento diga lo
                // contrario. «Personalizada» sin configuracion es el estado hibrido que hacia que el editor mostrase
                // los datos predeterminados bajo la etiqueta «Personalizada»; se repara al leer, no en la UI.
                UseCalculatedHeaderConfiguration = Header == null || (UseCalculatedHeaderConfiguration ?? false),
                Notes = Notes,
                AssociatedFrameConfiguration = StructuralSystemSchema.ReadCabecera(Header, allowStructural)
            };
        }

        public DynamicRackModuleDesign ToDesign(bool allowStructural = false)
        {
            return new DynamicRackModuleDesign
            {
                ModuleId = ModuleId,
                Kind = Kind,
                Length = Length,
                IsCalculated = IsCalculated,
                IsManualOverride = IsManualOverride,
                // Misma reparacion que ToDomain (I-40, ronda 3): sin cabecera guardada, procedencia calculada.
                UseCalculatedHeaderConfiguration = Header == null || (UseCalculatedHeaderConfiguration ?? false),
                Notes = Notes,
                HeaderConfiguration = StructuralSystemSchema.ReadCabecera(Header, allowStructural)
            };
        }
    }
}
