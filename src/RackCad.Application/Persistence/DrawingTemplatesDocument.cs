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
    /// The same register with each template as its text, so one that this build does not read does not keep it from reading the others. The names and
    /// the order are those of <see cref="DrawingTemplatesDocument"/>.
    /// </summary>
    internal sealed class StoredRegister
    {
        public int SchemaVersion { get; set; } = DrawingTemplatesDocument.CurrentSchemaVersion;

        public List<JsonElement> Cabeceras { get; set; } = new List<JsonElement>();

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<JsonElement> Sistemas { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<JsonElement> Vigas { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<JsonElement> Columnas { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<JsonElement> Marcos { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, Dictionary<string, SelectivePropertyValueDocument>> Vinculos { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement> Extensions { get; set; }
    }

    /// <summary>One template of the register that this build does not read: what it says of itself, why, and its text.</summary>
    internal sealed record UnreadTemplate(string List, string Kind, string Id, string Name, string Reason, JsonElement Entry)
    {
        internal const string OfCabeceras = nameof(StoredRegister.Cabeceras);

        internal const string OfSystems = nameof(StoredRegister.Sistemas);

        internal const string OfBeams = nameof(StoredRegister.Vigas);

        internal const string OfColumns = nameof(StoredRegister.Columnas);

        internal const string OfFrames = nameof(StoredRegister.Marcos);

        internal string Label => Kind + " " + (Name != null ? "«" + Name + "»" : Id != null ? "con identificador «" + Id + "»" : "sin nombre");

        // Only the cabeceras and the frente and level templates have links.
        internal bool MayOwnLinks(string id) => (List == OfCabeceras || List == OfSystems) && (Id == null || string.Equals(Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The register as it was read. Absent is a drawing with no templates written, which is valid; present but unreadable (corrupt, or of a
    /// later build) is never overwritten, because the next write would erase the templates it holds. One template that is not read does not make the
    /// register unreadable: it is named (<see cref="Notice"/>) and stays as it is (H264).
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

        /// <summary>The templates it has and this build does not read: every write keeps their text, and their ids are not of another one.</summary>
        internal IReadOnlyList<UnreadTemplate> Unread { get; private init; } = Array.Empty<UnreadTemplate>();

        /// <summary>The links of the ones that are not read, by the id they are stored with.</summary>
        internal IReadOnlyDictionary<string, TemplateLinks> UnreadLinks { get; private init; } = NoLinks;

        /// <summary>Which of its templates are not read and why; null when it reads them all, or none (<see cref="Error"/>).</summary>
        public string Notice => Unread.Count == 0 ? null
            : string.Join(" ", Unread.Select(one => "No se pudo leer la plantilla " + one.Label + ": " + Sentence(one.Reason))) + " Se conserva" + (Unread.Count == 1 ? string.Empty : "n")
              + " en el dibujo sin cambios y no se puede" + (Unread.Count == 1 ? string.Empty : "n") + " usar.";

        private static string Sentence(string reason) => reason.Trim().EndsWith(".", StringComparison.Ordinal) ? reason.Trim() : reason.Trim() + ".";

        /// <summary>That id is of a cabecera, frente or level template that is not read.</summary>
        public bool IsUnread(string id) => IsUnreadIn(id, UnreadTemplate.OfCabeceras, UnreadTemplate.OfSystems);

        public bool IsUnreadBeam(string id) => IsUnreadIn(id, UnreadTemplate.OfBeams);

        public bool IsUnreadColumn(string id) => IsUnreadIn(id, UnreadTemplate.OfColumns);

        public bool IsUnreadFrame(string id) => IsUnreadIn(id, UnreadTemplate.OfFrames);

        private bool IsUnreadIn(string id, params string[] lists)
            => !string.IsNullOrWhiteSpace(id) && Unread.Any(one => lists.Contains(one.List) && string.Equals(one.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Why a template with the id of one that is not read is not written.</summary>
        public const string UnreadText = "El dibujo tiene esa plantilla con datos que no se pueden leer: no se escribió nada, para no perderlos.";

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
                var stored = JsonSerializer.Deserialize<StoredRegister>(json, Options);
                if (stored == null) return Unreadable(null);
                if (stored.SchemaVersion > DrawingTemplatesDocument.CurrentSchemaVersion)
                    return Unreadable("lo escribió una versión más nueva de RackCad.");
                var document = new DrawingTemplatesDocument { SchemaVersion = stored.SchemaVersion, Vinculos = stored.Vinculos, Extensions = stored.Extensions };
                var unread = new List<UnreadTemplate>();
                (document.Cabeceras, var templates) = ReadEach<DrawingCabeceraTemplateDocument, DrawingCabeceraTemplate>(stored.Cabeceras, UnreadTemplate.OfCabeceras, "de cabecera", unread,
                    one => one.ToDomain(admitsStructural: true) is { } template && DrawingCabeceraTemplates.IsUsable(template) ? template : null);
                (document.Sistemas, var systems) = ReadEach<DrawingSystemTemplateDocument, DrawingSystemTemplate>(stored.Sistemas, UnreadTemplate.OfSystems, "de frente o de nivel", unread, one => one.ToDomain());
                (document.Vigas, var beams) = ReadEach<SteelBeamTemplateDocument, SteelBeamTemplate>(stored.Vigas, UnreadTemplate.OfBeams, "de viga", unread, one => one.ToDomain());
                (document.Columnas, var columns) = ReadEach<SteelColumnTemplateDocument, SteelColumnTemplate>(stored.Columnas, UnreadTemplate.OfColumns, "de columna", unread, one => one.ToDomain());
                // The ones of the trial build are not read, and the others of the drawing do not have to pay for it: they stay as they are.
                (document.Marcos, var frames) = ReadEach<SteelFrameTemplateDocument, SteelFrameTemplate>(stored.Marcos, UnreadTemplate.OfFrames, "de marco", unread, one => one.ToDomain(), IsOfTrial);

                // Two with one id is not of one entry: nobody knows which one the racks follow, also when one of them is not read.
                IEnumerable<string> UnreadIds(params string[] lists) => unread.Where(one => one.Id != null && lists.Contains(one.List)).Select(one => one.Id);
                if (Repeats(templates.Select(t => t.Id).Concat(systems.Select(t => t.Id)), UnreadIds(UnreadTemplate.OfCabeceras, UnreadTemplate.OfSystems))
                    || Repeats(beams.Select(t => t.Id), UnreadIds(UnreadTemplate.OfBeams)) || Repeats(columns.Select(t => t.Id), UnreadIds(UnreadTemplate.OfColumns))
                    || Repeats(frames.Select(t => t.Id), UnreadIds(UnreadTemplate.OfFrames)))
                    return Unreadable("dos plantillas tienen el mismo identificador.");

                // The links of a template that is no longer there (a build before them deleted it) are of nobody: the next write drops them. Those of
                // one that is not read stay with it; with one that does not even say its id, nobody knows which are its own.
                var links = new Dictionary<string, TemplateLinks>(StringComparer.OrdinalIgnoreCase);
                var unreadLinks = new Dictionary<string, TemplateLinks>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in document.Vinculos ?? new Dictionary<string, Dictionary<string, SelectivePropertyValueDocument>>())
                {
                    var id = pair.Key?.Trim();
                    var isRead = DrawingCabeceraTemplates.Find(templates, id) != null || SelectiveSystemTemplates.Find(systems, id) != null;
                    if (!isRead && !unread.Any(one => one.MayOwnLinks(id))) continue;
                    if (TemplateLinks.Of(pair.Value) is { IsEmpty: false } some) (isRead ? links : unreadLinks)[id ?? string.Empty] = some;
                }

                return new DrawingTemplatesRegister(document, templates, json, null, systems, links, beams, columns, frames) { Unread = unread, UnreadLinks = unreadLinks };
            }
            catch (Exception ex) when (IsOfTheData(ex))
            {
                return Unreadable(ex.Message);
            }
        }

        // What a text that is not what it should be throws. Anything else is a fault of this program, and it is not said to be one of the drawing.
        private static bool IsOfTheData(Exception ex) => ex is JsonException || ex is InvalidOperationException || ex is NotSupportedException || ex is ArgumentException;

        // Each entry of a list on its own: one that is not read goes apart with its text. «aside» are the ones left as they are with nothing to say.
        private static (List<TStored> Stored, List<T> Read) ReadEach<TStored, T>(List<JsonElement> entries, string list, string kind, List<UnreadTemplate> unread, Func<TStored, T> read,
            Func<TStored, bool> aside = null) where TStored : class where T : class
        {
            if (entries == null) return (null, new List<T>());
            var (stored, templates) = (new List<TStored>(), new List<T>());
            foreach (var entry in entries)
            {
                string reason = null;
                try
                {
                    var one = entry.Deserialize<TStored>(Options);
                    if (one != null && aside?.Invoke(one) == true)
                    {
                        stored.Add(one);
                        continue;
                    }

                    if (one != null && read(one) is { } template)
                    {
                        stored.Add(one);
                        templates.Add(template);
                        continue;
                    }
                }
                catch (Exception ex) when (IsOfTheData(ex))
                {
                    reason = ex.Message;
                }

                unread.Add(new UnreadTemplate(list, kind, TextOf(entry, nameof(DrawingCabeceraTemplateDocument.Id)), TextOf(entry, nameof(DrawingCabeceraTemplateDocument.Name)),
                    reason ?? "está incompleta.", entry));
            }

            return (stored, templates);
        }

        private static string TextOf(JsonElement entry, string property)
        {
            if (entry.ValueKind != JsonValueKind.Object) return null;
            var value = entry.EnumerateObject().Where(one => string.Equals(one.Name, property, StringComparison.OrdinalIgnoreCase)).Select(one => one.Value).LastOrDefault();
            return value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString().Trim() : null;
        }

        private static bool Repeats(IEnumerable<string> read, IEnumerable<string> unread)
        {
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var repeats = false;
            foreach (var id in read) repeats |= !known.Add(id.Trim());
            return repeats || unread.Any(known.Contains);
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
            Reserve(formed.Select(t => t?.Id).Concat(frentes.Select(t => t?.Id)), IsUnread);
            var links = new Dictionary<string, TemplateLinks>(Links, StringComparer.OrdinalIgnoreCase);
            foreach (var pair in changed ?? NoLinks) links[pair.Key.Trim()] = pair.Value;
            var vinculos = formed.Select(t => t?.Id).Concat(frentes.Select(t => t?.Id)).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim())
                .Where(id => links.TryGetValue(id, out var some) && !some.IsEmpty).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(id => id, StringComparer.Ordinal)
                .ToDictionary(id => id, id => links[id].ToDocument(), StringComparer.Ordinal);
            foreach (var pair in _document.Vinculos ?? new Dictionary<string, Dictionary<string, SelectivePropertyValueDocument>>())
                if (UnreadLinks.ContainsKey(pair.Key.Trim())) vinculos[pair.Key] = pair.Value;
            return TextOf(new DrawingTemplatesDocument
            {
                Cabeceras = formed.Select(DrawingCabeceraTemplateDocument.From).Where(t => t != null).ToList(),
                Sistemas = sistemas.Count == 0 ? null : sistemas,
                Vigas = _document.Vigas,
                Columnas = _document.Columnas,
                Marcos = _document.Marcos,
                Vinculos = vinculos.Count == 0 ? null : vinculos,
                Extensions = _document.Extensions,
            });
        }

        /// <summary>The text that stores these templates of beams (I-88) and everything else it held, as it was.</summary>
        public string WithBeams(IEnumerable<SteelBeamTemplate> beams)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            Reserve(beams.Select(one => one.Id), IsUnreadBeam);
            var vigas = beams.Select(beam => SteelBeamTemplateDocument.FromDomain(beam, _document.Vigas?.FirstOrDefault(one => string.Equals(one.Id?.Trim(), beam.Id, StringComparison.OrdinalIgnoreCase)))).ToList();
            return WithLoose(vigas.Count == 0 ? null : vigas, _document.Columnas, _document.Marcos);
        }

        /// <summary>The same with these templates of columns.</summary>
        public string WithColumns(IEnumerable<SteelColumnTemplate> columns)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            Reserve(columns.Select(one => one.Id), IsUnreadColumn);
            var columnas = columns.Select(column => SteelColumnTemplateDocument.FromDomain(column, _document.Columnas?.FirstOrDefault(one => string.Equals(one.Id?.Trim(), column.Id, StringComparison.OrdinalIgnoreCase)))).ToList();
            return WithLoose(_document.Vigas, columnas.Count == 0 ? null : columnas, _document.Marcos);
        }

        /// <summary>The same with these templates of frames.</summary>
        public string WithFrames(IEnumerable<SteelFrameTemplate> frames)
        {
            if (!IsReadable) throw new InvalidOperationException(Error);
            Reserve(frames.Select(one => one.Id), IsUnreadFrame);
            var before = _document.Marcos ?? new List<SteelFrameTemplateDocument>();
            var marcos = frames.Select(frame => SteelFrameTemplateDocument.FromDomain(frame, before.FirstOrDefault(one => !IsOfTrial(one) && string.Equals(one.Id?.Trim(), frame.Id, StringComparison.OrdinalIgnoreCase))))
                .Concat(before.Where(IsOfTrial)).ToList();
            return WithLoose(_document.Vigas, _document.Columnas, marcos.Count == 0 ? null : marcos);
        }

        private static bool IsOfTrial(SteelFrameTemplateDocument stored) => stored != null && SteelFrameDocument.IsOfTrial(stored.SchemaVersion);

        private string WithLoose(List<SteelBeamTemplateDocument> vigas, List<SteelColumnTemplateDocument> columnas, List<SteelFrameTemplateDocument> marcos) => TextOf(new DrawingTemplatesDocument
        {
            Cabeceras = _document.Cabeceras,
            Sistemas = _document.Sistemas,
            Vigas = vigas,
            Columnas = columnas,
            Marcos = marcos,
            Vinculos = _document.Vinculos,
            Extensions = _document.Extensions,
        });

        // Every write goes through here: the templates that are not read go after the others of their list, with the text they had.
        private string TextOf(DrawingTemplatesDocument document)
        {
            if (Unread.Count == 0) return JsonSerializer.Serialize(document, Options);
            List<JsonElement> WithUnread<TStored>(List<TStored> read, string list)
            {
                var kept = Unread.Where(one => one.List == list).Select(one => one.Entry).ToList();
                return read == null && kept.Count == 0 ? null : (read ?? new List<TStored>()).Select(one => JsonSerializer.SerializeToElement(one, Options)).Concat(kept).ToList();
            }

            return JsonSerializer.Serialize(new StoredRegister
            {
                SchemaVersion = document.SchemaVersion,
                Cabeceras = WithUnread(document.Cabeceras, UnreadTemplate.OfCabeceras),
                Sistemas = WithUnread(document.Sistemas, UnreadTemplate.OfSystems),
                Vigas = WithUnread(document.Vigas, UnreadTemplate.OfBeams),
                Columnas = WithUnread(document.Columnas, UnreadTemplate.OfColumns),
                Marcos = WithUnread(document.Marcos, UnreadTemplate.OfFrames),
                Vinculos = document.Vinculos,
                Extensions = document.Extensions,
            }, Options);
        }

        // The rules refuse it before, with its reason: this keeps a write that forgot to ask from leaving two with one id.
        private static void Reserve(IEnumerable<string> ids, Func<string, bool> isUnread)
        {
            if (ids.Any(isUnread)) throw new InvalidOperationException(UnreadText);
        }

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
