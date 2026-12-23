using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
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

        /// <summary>
        /// The templates of loose steel beams (I-88, ADR-0085). Not written while there are none; a build before them keeps them as one more thing it does not know.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SteelBeamTemplateDocument> Vigas { get; set; }

        /// <summary>The templates of loose steel columns (I-88, ADR-0086), as those of beams.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SteelColumnTemplateDocument> Columnas { get; set; }

        /// <summary>The templates of rigid frames (I-88, ADR-0087), the same.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SteelFrameTemplateDocument> Marcos { get; set; }

        /// <summary>
        /// The variables and formulas of the templates (I-74 Lote 21, ADR-0066): by the id of the template, and by the token of the field. They are
        /// beside the templates and not in them, so a build before this one reads the templates with their numbers, writes them, and keeps this map
        /// as one more thing it does not know. Not written while there is none.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, Dictionary<string, SelectivePropertyValueDocument>> Vinculos { get; set; }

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
        private static readonly JsonSerializerOptions Options = CreateOptions();

        private static readonly IReadOnlyDictionary<string, TemplateLinks> NoLinks = new Dictionary<string, TemplateLinks>();

        private readonly DrawingTemplatesDocument _document;

        private DrawingTemplatesRegister(DrawingTemplatesDocument document, IReadOnlyList<DrawingCabeceraTemplate> cabeceras, string json, string error,
            IReadOnlyList<DrawingSystemTemplate> systems = null, IReadOnlyDictionary<string, TemplateLinks> links = null, IReadOnlyList<SteelBeamTemplate> beams = null,
            IReadOnlyList<SteelColumnTemplate> columns = null, IReadOnlyList<SteelFrameTemplate> frames = null)
        {
            Beams = beams ?? Array.Empty<SteelBeamTemplate>();
            Columns = columns ?? Array.Empty<SteelColumnTemplate>();
            Frames = frames ?? Array.Empty<SteelFrameTemplate>();
            _document = document;
            Links = links ?? NoLinks;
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

        /// <summary>The templates of loose steel beams (I-88).</summary>
        public IReadOnlyList<SteelBeamTemplate> Beams { get; }

        /// <summary>The templates of loose steel columns (I-88).</summary>
        public IReadOnlyList<SteelColumnTemplate> Columns { get; }

        /// <summary>The templates of rigid frames (I-88).</summary>
        public IReadOnlyList<SteelFrameTemplate> Frames { get; }

        /// <summary>The links of the templates it has, by the id of the template (compared without case); only those with some (I-74 Lote 21).</summary>
        public IReadOnlyDictionary<string, TemplateLinks> Links { get; }

        /// <summary>What governs the fields of that template; <see cref="TemplateLinks.None"/> when nothing does.</summary>
        public TemplateLinks LinksOf(string id) => id != null && Links.TryGetValue(id.Trim(), out var links) ? links : TemplateLinks.None;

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

                var beams = new List<SteelBeamTemplate>();
                foreach (var stored in document.Vigas ?? new List<SteelBeamTemplateDocument>())
                {
                    var template = stored?.ToDomain();
                    if (template == null) return Unreadable("una plantilla de viga está incompleta.");
                    if (beams.Any(one => string.Equals(one.Id, template.Id, StringComparison.OrdinalIgnoreCase))) return Unreadable("dos plantillas tienen el mismo identificador.");
                    beams.Add(template);
                }

                var columns = new List<SteelColumnTemplate>();
                foreach (var stored in document.Columnas ?? new List<SteelColumnTemplateDocument>())
                {
                    var template = stored?.ToDomain();
                    if (template == null) return Unreadable("una plantilla de columna está incompleta.");
                    if (columns.Any(one => string.Equals(one.Id, template.Id, StringComparison.OrdinalIgnoreCase))) return Unreadable("dos plantillas tienen el mismo identificador.");
                    columns.Add(template);
                }

                var frames = new List<SteelFrameTemplate>();
                foreach (var stored in document.Marcos ?? new List<SteelFrameTemplateDocument>())
                {
                    // The ones of the trial build are not read, and the others of the drawing do not have to pay for it: they stay as they are.
                    if (IsOfTrial(stored)) continue;
                    var template = stored?.ToDomain();
                    if (template == null) return Unreadable("una plantilla de marco está incompleta.");
                    if (frames.Any(one => string.Equals(one.Id, template.Id, StringComparison.OrdinalIgnoreCase))) return Unreadable("dos plantillas tienen el mismo identificador.");
                    frames.Add(template);
                }

                // The links of a template that is no longer there (a build before them deleted it) are of nobody: the next write drops them.
                var links = new Dictionary<string, TemplateLinks>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in document.Vinculos ?? new Dictionary<string, Dictionary<string, SelectivePropertyValueDocument>>())
                {
                    var id = pair.Key?.Trim();
                    if (DrawingCabeceraTemplates.Find(templates, id) == null && SelectiveSystemTemplates.Find(systems, id) == null) continue;
                    if (TemplateLinks.Of(pair.Value) is { IsEmpty: false } some) links[id] = some;
                }

                return new DrawingTemplatesRegister(document, templates, json, null, systems, links, beams, columns, frames);
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is NotSupportedException || ex is ArgumentException)
            {
                return Unreadable(ex.Message);
            }
        }

        /// <summary>The text that stores these cabeceras, the frente and level templates it has, and what it held and this build does not know.</summary>
        public string With(IEnumerable<DrawingCabeceraTemplate> cabeceras) => With(cabeceras, Systems);

        /// <summary>
        /// The text that stores these templates, with the links of the ones that stay and what the register held and this build does not know.
        /// <paramref name="changed"/> are the templates whose links are others now, with their new ones.
        /// </summary>
        public string With(IEnumerable<DrawingCabeceraTemplate> cabeceras, IEnumerable<DrawingSystemTemplate> systems, IReadOnlyDictionary<string, TemplateLinks> changed = null)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            var (formed, frentes) = ((cabeceras ?? Enumerable.Empty<DrawingCabeceraTemplate>()).ToList(), (systems ?? Enumerable.Empty<DrawingSystemTemplate>()).ToList());
            var sistemas = frentes.Select(DrawingSystemTemplateDocument.From).Where(t => t != null).ToList();
            var links = new Dictionary<string, TemplateLinks>(Links, StringComparer.OrdinalIgnoreCase);
            foreach (var pair in changed ?? NoLinks) links[pair.Key.Trim()] = pair.Value;
            var vinculos = formed.Select(t => t?.Id).Concat(frentes.Select(t => t?.Id)).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim())
                .Where(id => links.TryGetValue(id, out var some) && !some.IsEmpty).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(id => id, StringComparer.Ordinal)
                .ToDictionary(id => id, id => links[id].ToDocument(), StringComparer.Ordinal);
            return JsonSerializer.Serialize(new DrawingTemplatesDocument
            {
                Cabeceras = formed.Select(DrawingCabeceraTemplateDocument.From).Where(t => t != null).ToList(),
                Sistemas = sistemas.Count == 0 ? null : sistemas,
                Vigas = _document.Vigas,
                Columnas = _document.Columnas,
                Marcos = _document.Marcos,
                Vinculos = vinculos.Count == 0 ? null : vinculos,
                Extensions = _document.Extensions,
            }, Options);
        }

        /// <summary>The text that stores these templates of beams (I-88) and everything else it held, as it was.</summary>
        public string WithBeams(IEnumerable<SteelBeamTemplate> beams)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            var vigas = beams.Select(beam => SteelBeamTemplateDocument.FromDomain(beam, _document.Vigas?.FirstOrDefault(one => string.Equals(one.Id?.Trim(), beam.Id, StringComparison.OrdinalIgnoreCase)))).ToList();
            return WithLoose(vigas.Count == 0 ? null : vigas, _document.Columnas, _document.Marcos);
        }

        /// <summary>The same with these templates of columns.</summary>
        public string WithColumns(IEnumerable<SteelColumnTemplate> columns)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            var columnas = columns.Select(column => SteelColumnTemplateDocument.FromDomain(column, _document.Columnas?.FirstOrDefault(one => string.Equals(one.Id?.Trim(), column.Id, StringComparison.OrdinalIgnoreCase)))).ToList();
            return WithLoose(_document.Vigas, columnas.Count == 0 ? null : columnas, _document.Marcos);
        }

        /// <summary>The same with these templates of frames.</summary>
        public string WithFrames(IEnumerable<SteelFrameTemplate> frames)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            var before = _document.Marcos ?? new List<SteelFrameTemplateDocument>();
            var marcos = frames.Select(frame => SteelFrameTemplateDocument.FromDomain(frame, before.FirstOrDefault(one => !IsOfTrial(one) && string.Equals(one.Id?.Trim(), frame.Id, StringComparison.OrdinalIgnoreCase))))
                .Concat(before.Where(IsOfTrial)).ToList();
            return WithLoose(_document.Vigas, _document.Columnas, marcos.Count == 0 ? null : marcos);
        }

        private static bool IsOfTrial(SteelFrameTemplateDocument stored) => stored != null && SteelFrameDocument.IsOfTrial(stored.SchemaVersion);

        private string WithLoose(List<SteelBeamTemplateDocument> vigas, List<SteelColumnTemplateDocument> columnas, List<SteelFrameTemplateDocument> marcos) => JsonSerializer.Serialize(new DrawingTemplatesDocument
        {
            Cabeceras = _document.Cabeceras,
            Sistemas = _document.Sistemas,
            Vigas = vigas,
            Columnas = columnas,
            Marcos = marcos,
            Vinculos = _document.Vinculos,
            Extensions = _document.Extensions,
        }, Options);

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            PersistedBoundExpressionJson.AddConverter(options);
            return options;
        }

        /// <summary>The text that stores the cabeceras it has and these frente and level templates.</summary>
        public string WithSystems(IEnumerable<DrawingSystemTemplate> systems) => With(Cabeceras, systems);
    }
}
