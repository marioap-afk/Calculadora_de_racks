using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Application.RackFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-76: the register of the templates of one drawing («Plantillas»), one entry of its Named Objects Dictionary. It holds every template of
    /// the drawing, also those no rack uses; a rack carries its own copy of the ones it uses, so it opens and draws without this register.
    /// </summary>
    public sealed class DrawingTemplatesDocument
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        public List<DrawingCabeceraTemplateDocument> Cabeceras { get; set; } = new List<DrawingCabeceraTemplateDocument>();

        /// <summary>
        /// The frente and level templates of a Selectivo (I-76, 2026-12-14). Not written while there are none, so a register of cabeceras
        /// only keeps its bytes; a build before them keeps them as one more thing it does not know.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<DrawingSystemTemplateDocument> Sistemas { get; set; }

        /// <summary>What a later build added and this one does not know: kept in every write (the kinds of templates that come after the cabeceras).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> Extensions { get; set; }
    }

    /// <summary>
    /// The register as it was read. Absent is a drawing with no templates written, which is valid; present but unreadable (corrupt, or of a
    /// later build) is never overwritten, because the next write would erase the templates it holds.
    /// </summary>
    public sealed class DrawingTemplatesRegister
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private readonly DrawingTemplatesDocument _document;

        private DrawingTemplatesRegister(DrawingTemplatesDocument document, IReadOnlyList<DrawingCabeceraTemplate> cabeceras, string json, string error,
            IReadOnlyList<DrawingSystemTemplate> systems = null)
        {
            _document = document;
            Cabeceras = cabeceras;
            Systems = systems ?? Array.Empty<DrawingSystemTemplate>();
            Json = json ?? string.Empty;
            Error = error;
        }

        public bool IsReadable => Error == null;

        /// <summary>Why it cannot be read; null when it can.</summary>
        public string Error { get; }

        public IReadOnlyList<DrawingCabeceraTemplate> Cabeceras { get; }

        /// <summary>The frente and level templates (I-76).</summary>
        public IReadOnlyList<DrawingSystemTemplate> Systems { get; }

        /// <summary>The stored text; empty without register.</summary>
        public string Json { get; }

        /// <summary>The drawing has no register.</summary>
        public static DrawingTemplatesRegister Empty { get; } =
            new DrawingTemplatesRegister(new DrawingTemplatesDocument(), Array.Empty<DrawingCabeceraTemplate>(), null, null);

        public static DrawingTemplatesRegister Unreadable(string error)
            => new DrawingTemplatesRegister(null, Array.Empty<DrawingCabeceraTemplate>(), null,
                "No se pudo leer el registro de plantillas del dibujo: " + (string.IsNullOrWhiteSpace(error) ? "no tiene datos." : error.Trim()));

        public static DrawingTemplatesRegister Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Unreadable(null);
            try
            {
                var document = JsonSerializer.Deserialize<DrawingTemplatesDocument>(json, Options);
                if (document == null) return Unreadable(null);
                if (document.SchemaVersion > DrawingTemplatesDocument.CurrentSchemaVersion)
                    return Unreadable("lo escribió una versión más nueva de RackCad.");
                var templates = new List<DrawingCabeceraTemplate>();
                foreach (var stored in document.Cabeceras ?? new List<DrawingCabeceraTemplateDocument>())
                {
                    var template = stored?.ToDomain(admitsStructural: true);
                    if (!DrawingCabeceraTemplates.IsUsable(template)) return Unreadable("una plantilla está incompleta.");
                    if (DrawingCabeceraTemplates.Find(templates, template.Id) != null) return Unreadable("dos plantillas tienen el mismo identificador.");
                    templates.Add(template);
                }

                var systems = new List<DrawingSystemTemplate>();
                foreach (var stored in document.Sistemas ?? new List<DrawingSystemTemplateDocument>())
                {
                    var template = stored?.ToDomain();
                    if (template == null) return Unreadable("una plantilla de frente o de nivel está incompleta.");
                    if (SelectiveSystemTemplates.Find(systems, template.Id) != null || DrawingCabeceraTemplates.Find(templates, template.Id) != null)
                        return Unreadable("dos plantillas tienen el mismo identificador.");
                    systems.Add(template);
                }

                return new DrawingTemplatesRegister(document, templates, json, null, systems);
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is NotSupportedException || ex is ArgumentException)
            {
                return Unreadable(ex.Message);
            }
        }

        /// <summary>The text that stores these cabeceras, the frente and level templates it has, and what it held and this build does not know.</summary>
        public string With(IEnumerable<DrawingCabeceraTemplate> cabeceras) => With(cabeceras, Systems);

        /// <summary>The text that stores these templates, with what the register held and this build does not know.</summary>
        public string With(IEnumerable<DrawingCabeceraTemplate> cabeceras, IEnumerable<DrawingSystemTemplate> systems)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            var sistemas = (systems ?? Enumerable.Empty<DrawingSystemTemplate>()).Select(DrawingSystemTemplateDocument.From).Where(t => t != null).ToList();
            return JsonSerializer.Serialize(new DrawingTemplatesDocument
            {
                Cabeceras = (cabeceras ?? Enumerable.Empty<DrawingCabeceraTemplate>()).Select(DrawingCabeceraTemplateDocument.From).Where(t => t != null).ToList(),
                Sistemas = sistemas.Count == 0 ? null : sistemas,
                Extensions = _document.Extensions,
            }, Options);
        }

        /// <summary>The text that stores the cabeceras it has and these frente and level templates.</summary>
        public string WithSystems(IEnumerable<DrawingSystemTemplate> systems) => With(Cabeceras, systems);
    }
}
