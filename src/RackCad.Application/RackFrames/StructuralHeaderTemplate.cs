using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// Template of a STRUCTURAL BOLTED cabecera (ADR-0053). It names every piece — post, base plate, lattice plate
    /// and the celosía profiles — and where the celosía starts. Unlike <see cref="RackFrameTemplate"/> there is NO
    /// fallback to <c>defaults.json</c>: an empty or wrong piece is a catalog error, not something to paper over.
    /// </summary>
    public sealed class StructuralHeaderTemplate
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public double DefaultHeight { get; set; }
        public double DefaultDepth { get; set; }

        public string Post { get; set; }
        public string BasePlate { get; set; }
        public string LatticePlate { get; set; }
        public string HorizontalProfile { get; set; }
        public string DiagonalProfile { get; set; }

        /// <summary>Elevation (in) of the LOWER edge of the first lattice plate. Null = the template does not say.</summary>
        public double? CelosiaStartElevation { get; set; }

        public BracingPattern DefaultArrangement { get; set; } = BracingPattern.SingleDiagonal;

        public override string ToString() => Name ?? Id;
    }

    /// <summary>
    /// Loads the structural templates from their OWN file. They never travel in <c>header-templates.json</c>: that
    /// file, <see cref="RackFrameTemplateProvider.Load"/> and <see cref="RackFrameTemplateCatalog.All"/> feed the
    /// classic configurator, the embedded context and the user templates, which must keep offering exactly what
    /// they offer today. A missing or empty file means "no structural templates" — there is no hardcoded fallback.
    /// </summary>
    public sealed class StructuralHeaderTemplateProvider
    {
        public const string TemplatesFile = "structural-header-templates.json";

        private static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

        private readonly string directory;

        public StructuralHeaderTemplateProvider(string directory)
        {
            this.directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        /// <summary>Points at the <c>catalogs</c> folder next to the executing assembly (see <see cref="Catalogs.CatalogDirectory"/>).</summary>
        public static StructuralHeaderTemplateProvider FromBaseDirectory()
        {
            return new StructuralHeaderTemplateProvider(Catalogs.CatalogDirectory.Resolve());
        }

        public IReadOnlyList<StructuralHeaderTemplate> Load()
        {
            var path = Path.Combine(directory, TemplatesFile);

            if (!File.Exists(path))
            {
                return new List<StructuralHeaderTemplate>();
            }

            var json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<StructuralHeaderTemplate>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<StructuralHeaderTemplate>>(json, SerializerOptions)
                    ?? new List<StructuralHeaderTemplate>();
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    "El catalogo de plantillas '" + TemplatesFile + "' no es JSON valido: " + ex.Message, ex);
            }
        }

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }
    }
}
