using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Stable, serialization-friendly snapshot of a configuration's source of truth
    /// (metadata, posts, plates, horizontals, panels). Derived data (Members, exceptions)
    /// is intentionally omitted and regenerated on load. Decoupling the file schema from the
    /// domain model keeps saved projects readable across model refactors.
    /// </summary>
    public sealed class RackFrameProjectDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Name { get; set; }
        public string Units { get; set; }
        public double Height { get; set; }
        public double Depth { get; set; }

        // ---- Structural bolted cabecera (ADR-0053, decision 4) ----
        // Both members are WRITTEN ONLY for a structural cabecera. A formed one must keep its exact bytes: an older
        // build reads these documents with a closed vocabulary (AUTH-13), so a stray member — even a null — would
        // make every existing rack unreadable to it.

        /// <summary>Null = formed (every document before I-72).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FrameConstruction? Construction { get; set; }

        /// <summary>Elevation (in) of the lower edge of the first lattice plate. Null on a formed cabecera; on a
        /// structural one a missing value makes the document invalid.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? CelosiaStartElevation { get; set; }

        /// <summary>Why a default read refuses a structural bolted cabecera (ADR-0053).</summary>
        public const string StructuralRejection =
            "La cabecera es estructural atornillada: solo se abre como cabecera suelta en la ventana RackCad.";

        /// <summary>True when this document declares a structural bolted cabecera. A method, not a property: a
        /// property would be serialized.</summary>
        public bool IsStructural() => Construction == FrameConstruction.StructuralBolted;

        /// <summary>
        /// The LOOSE-CABECERA read: the only one that accepts a structural bolted cabecera. Everything that receives a
        /// cabecera as part of a system — and every read that existed before I-72 — goes through
        /// <see cref="ToConfiguration"/>, which refuses it.
        /// </summary>
        public RackFrameConfiguration ToLooseCabeceraConfiguration()
        {
            if (!IsStructural())
            {
                return ToModel(structural: false);
            }

            if (!CelosiaStartElevation.HasValue)
            {
                throw new InvalidOperationException("La cabecera estructural no dice dónde empieza su celosía.");
            }

            return ToModel(structural: true);
        }

        /// <summary>Post peralte (in); nullable so legacy projects fall back to 0 = inherit the profile width.</summary>
        public double? PostPeralte { get; set; }

        // Nullable so legacy projects without these fields fall back to the built-in defaults.
        public int? CelosiaStartTroquel { get; set; }
        public int? DiagonalStartOffsetTroqueles { get; set; }
        public int? DiagonalEndOffsetTroqueles { get; set; }
        public int? DiagonalDoubleSpacingTroqueles { get; set; }
        public int? HorizontalDoubleOffsetTroqueles { get; set; }
        public double? PasoTroquel { get; set; }
        public double? PanelClear { get; set; }

        public string StandardBaselineId { get; set; }
        public string StandardBaselineVersion { get; set; }
        public PostDocument LeftPost { get; set; }
        public PostDocument RightPost { get; set; }
        public PlateDocument LeftBasePlate { get; set; }
        public PlateDocument RightBasePlate { get; set; }
        public List<HorizontalDocument> Horizontals { get; set; } = new List<HorizontalDocument>();
        public List<PanelDocument> Panels { get; set; } = new List<PanelDocument>();

        /// <summary>
        /// The fields of a LOOSE cabecera governed by a project variable (I-74 Lote 20, ADR-0064 §3), by the token of their property; null, and then
        /// not written, when there are none. The wrapper answers for them (<see cref="LinkedSystemSchema"/>): a cabecera nested in a rack has none.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, SelectivePropertyValueDocument> PropertyValues { get; set; }

        /// <summary>
        /// Only in a design of the LIBRARY (ADR-0057): the formula of each of its links as it is typed, by the token of its field, as
        /// <see cref="DynamicRackSystemDocument.TemplateFormulas"/>.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string> TemplateFormulas { get; set; }

        /// <summary>True when the cabecera has a field governed by a variable. A method, not a property: a property would be serialized.</summary>
        public bool CarriesLinks() => PropertyValues != null && PropertyValues.Count > 0;

        /// <summary>
        /// The document of a LOOSE cabecera: the one of <see cref="FromConfiguration"/> and the links of its fields. Whoever writes a cabecera inside
        /// a rack, or in a file of its own, calls the other: there the links have no drawing to take their value from.
        /// </summary>
        public static RackFrameProjectDocument FromLooseConfiguration(RackFrameConfiguration configuration)
        {
            var document = FromConfiguration(configuration);
            document.PropertyValues = ValueLinksJson.ToDocument(configuration.ValueLinks);
            return document;
        }

        public static RackFrameProjectDocument FromConfiguration(RackFrameConfiguration configuration)
        {
            var structural = configuration.Construction == FrameConstruction.StructuralBolted;
            var document = new RackFrameProjectDocument
            {
                Name = configuration.Name,
                Units = configuration.Units,
                Height = configuration.Height,
                Depth = configuration.Depth,
                Construction = structural ? FrameConstruction.StructuralBolted : (FrameConstruction?)null,
                CelosiaStartElevation = structural ? configuration.CelosiaStartElevation : null,
                PostPeralte = configuration.PostPeralte,
                CelosiaStartTroquel = configuration.CelosiaStartTroquel,
                DiagonalStartOffsetTroqueles = configuration.DiagonalStartOffsetTroqueles,
                DiagonalEndOffsetTroqueles = configuration.DiagonalEndOffsetTroqueles,
                DiagonalDoubleSpacingTroqueles = configuration.DiagonalDoubleSpacingTroqueles,
                HorizontalDoubleOffsetTroqueles = configuration.HorizontalDoubleOffsetTroqueles,
                PasoTroquel = configuration.PasoTroquel,
                PanelClear = configuration.PanelClear,
                StandardBaselineId = configuration.StandardBaselineId,
                StandardBaselineVersion = configuration.StandardBaselineVersion,
                LeftPost = PostDocument.From(configuration.LeftPost, structural),
                RightPost = PostDocument.From(configuration.RightPost, structural),
                LeftBasePlate = PlateDocument.From(configuration.LeftBasePlate),
                RightBasePlate = PlateDocument.From(configuration.RightBasePlate)
            };

            foreach (var horizontal in configuration.Horizontals)
            {
                document.Horizontals.Add(HorizontalDocument.From(horizontal, structural));
            }

            foreach (var panel in configuration.BracingPanels)
            {
                document.Panels.Add(PanelDocument.From(panel));
            }

            return document;
        }

        /// <summary>
        /// The DEFAULT read. It refuses a structural bolted cabecera with its reason (ADR-0053): the standalone
        /// stores, the nested cabeceras of a Selectivo, a Dinámico or a Push Back, and anything written later all land
        /// here, so a forgotten entry fails closed instead of drawing a structural cabecera as a formed one.
        /// </summary>
        public RackFrameConfiguration ToConfiguration()
        {
            if (IsStructural())
            {
                throw new InvalidOperationException(StructuralRejection);
            }

            return ToModel(structural: false);
        }

        private RackFrameConfiguration ToModel(bool structural)
        {
            // Legacy fallbacks come from the DOMAIN defaults (a fresh configuration), not re-declared
            // literals: if the standard changes there, loaded legacy projects follow it.
            var domainDefaults = new RackFrameConfiguration();

            var configuration = new RackFrameConfiguration
            {
                Name = Name,
                Units = string.IsNullOrWhiteSpace(Units) ? "in" : Units,
                Height = Height,
                Depth = Depth,
                Construction = structural ? FrameConstruction.StructuralBolted : FrameConstruction.Formed,
                CelosiaStartElevation = structural ? CelosiaStartElevation : null,
                PostPeralte = PostPeralte ?? 0.0, // legacy: 0 = inherit the profile width
                CelosiaStartTroquel = CelosiaStartTroquel ?? domainDefaults.CelosiaStartTroquel,
                DiagonalStartOffsetTroqueles = DiagonalStartOffsetTroqueles ?? domainDefaults.DiagonalStartOffsetTroqueles,
                DiagonalEndOffsetTroqueles = DiagonalEndOffsetTroqueles ?? domainDefaults.DiagonalEndOffsetTroqueles,
                DiagonalDoubleSpacingTroqueles = DiagonalDoubleSpacingTroqueles ?? domainDefaults.DiagonalDoubleSpacingTroqueles,
                HorizontalDoubleOffsetTroqueles = HorizontalDoubleOffsetTroqueles ?? domainDefaults.HorizontalDoubleOffsetTroqueles,
                PasoTroquel = PasoTroquel ?? domainDefaults.PasoTroquel,
                PanelClear = PanelClear ?? domainDefaults.PanelClear,
                StandardBaselineId = StandardBaselineId,
                StandardBaselineVersion = StandardBaselineVersion,
                LeftPost = LeftPost?.ToDomain(PostSide.Left, structural),
                RightPost = RightPost?.ToDomain(PostSide.Right, structural),
                LeftBasePlate = LeftBasePlate?.ToDomain(PostSide.Left),
                RightBasePlate = RightBasePlate?.ToDomain(PostSide.Right)
            };

            foreach (var horizontal in Horizontals ?? new List<HorizontalDocument>())
            {
                configuration.Horizontals.Add(horizontal.ToDomain(structural));
            }

            foreach (var panel in Panels ?? new List<PanelDocument>())
            {
                configuration.BracingPanels.Add(panel.ToDomain());
            }

            ValueLinksJson.Put(configuration.ValueLinks, PropertyValues);
            return configuration;
        }
    }

    public sealed class PostDocument
    {
        public string PostCatalogId { get; set; }
        public string Description { get; set; }
        public bool HasReinforcement { get; set; }
        public string ReinforcementCatalogId { get; set; }
        public double ReinforcementHeight { get; set; }

        /// <summary>Structural bolted only; never written for a formed cabecera (see the cabecera document).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string LatticePlateCatalogId { get; set; }

        public static PostDocument From(PostAssembly post, bool structural = false)
        {
            return post == null ? null : new PostDocument
            {
                PostCatalogId = post.PostCatalogId,
                Description = post.Description,
                HasReinforcement = post.HasReinforcement,
                ReinforcementCatalogId = post.ReinforcementCatalogId,
                ReinforcementHeight = post.ReinforcementHeight,
                LatticePlateCatalogId = structural && !string.IsNullOrWhiteSpace(post.LatticePlateCatalogId)
                    ? post.LatticePlateCatalogId
                    : null
            };
        }

        public PostAssembly ToDomain(PostSide side, bool structural = false)
        {
            return new PostAssembly
            {
                Side = side,
                PostCatalogId = PostCatalogId,
                Description = Description,
                HasReinforcement = HasReinforcement,
                ReinforcementCatalogId = ReinforcementCatalogId,
                ReinforcementHeight = ReinforcementHeight,
                LatticePlateCatalogId = structural ? LatticePlateCatalogId : null
            };
        }
    }

    public sealed class PlateDocument
    {
        public string PlateCatalogId { get; set; }
        public string Description { get; set; }
        public string ConnectionPointId { get; set; }

        /// <summary>Manual plate PERALTE override (in). Null in legacy files → derived from the post.</summary>
        public double? PeralteOverride { get; set; }

        public static PlateDocument From(BasePlatePlacement plate)
        {
            return plate == null ? null : new PlateDocument
            {
                PlateCatalogId = plate.PlateCatalogId,
                Description = plate.Description,
                ConnectionPointId = plate.ConnectionPointId,
                PeralteOverride = plate.PeralteOverride
            };
        }

        public BasePlatePlacement ToDomain(PostSide side)
        {
            return new BasePlatePlacement
            {
                PostSide = side,
                PlateCatalogId = PlateCatalogId,
                Description = Description,
                ConnectionPointId = ConnectionPointId,
                PeralteOverride = PeralteOverride
            };
        }
    }

    public sealed class HorizontalDocument
    {
        public string Id { get; set; }
        public int Number { get; set; }
        public double Elevation { get; set; }
        public string ProfileId { get; set; }
        public int Quantity { get; set; }
        public FrameSide MountingFace { get; set; }

        /// <summary>
        /// Structural bolted only (I-72 A-13): the side of the travesaño of the UPPER holes. Never written for a
        /// formed cabecera, nor when the upper holes carry no travesaño (see the cabecera document): every document
        /// written before A-13 keeps its exact bytes.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FrameSide? UpperMountingFace { get; set; }

        public FrameComponentState State { get; set; }
        public string Notes { get; set; }
        public bool IsStandard { get; set; }

        public static HorizontalDocument From(FrameHorizontal horizontal, bool structural = false)
        {
            return new HorizontalDocument
            {
                Id = horizontal.Id,
                Number = horizontal.Number,
                Elevation = horizontal.Elevation,
                ProfileId = horizontal.ProfileId,
                Quantity = horizontal.Quantity,
                MountingFace = horizontal.MountingFace,
                UpperMountingFace = structural ? horizontal.UpperMountingFace : null,
                State = horizontal.State,
                Notes = horizontal.Notes,
                IsStandard = horizontal.IsStandard
            };
        }

        public FrameHorizontal ToDomain(bool structural = false)
        {
            return new FrameHorizontal
            {
                Id = Id,
                Number = Number,
                Elevation = Elevation,
                ProfileId = ProfileId,
                Quantity = Quantity,
                MountingFace = MountingFace,
                UpperMountingFace = structural ? UpperMountingFace : null,
                State = State,
                Notes = Notes,
                IsStandard = IsStandard
            };
        }
    }

    public sealed class PanelDocument
    {
        public string PanelId { get; set; }
        public int Number { get; set; }
        public string LowerHorizontalId { get; set; }
        public string UpperHorizontalId { get; set; }
        public BracingPattern Arrangement { get; set; }
        public FrameSide MountingFace { get; set; }
        public string DiagonalProfileId { get; set; }
        public DiagonalDirection DiagonalDirection { get; set; }
        public string StartConnectionPointId { get; set; }
        public string EndConnectionPointId { get; set; }
        public bool IsStandard { get; set; }
        public bool IsException { get; set; }

        public static PanelDocument From(BracingPanel panel)
        {
            return new PanelDocument
            {
                PanelId = panel.PanelId,
                Number = panel.Number,
                LowerHorizontalId = panel.LowerHorizontalId,
                UpperHorizontalId = panel.UpperHorizontalId,
                Arrangement = panel.Arrangement,
                MountingFace = panel.MountingFace,
                DiagonalProfileId = panel.DiagonalProfileId,
                DiagonalDirection = panel.DiagonalDirection,
                StartConnectionPointId = panel.StartConnectionPointId,
                EndConnectionPointId = panel.EndConnectionPointId,
                IsStandard = panel.IsStandard,
                IsException = panel.IsException
            };
        }

        public BracingPanel ToDomain()
        {
            return new BracingPanel
            {
                PanelId = PanelId,
                Number = Number,
                LowerHorizontalId = LowerHorizontalId,
                UpperHorizontalId = UpperHorizontalId,
                Arrangement = Arrangement,
                MountingFace = MountingFace,
                DiagonalProfileId = DiagonalProfileId,
                DiagonalDirection = DiagonalDirection,
                StartConnectionPointId = StartConnectionPointId,
                EndConnectionPointId = EndConnectionPointId,
                IsStandard = IsStandard,
                IsException = IsException
            };
        }
    }
}
