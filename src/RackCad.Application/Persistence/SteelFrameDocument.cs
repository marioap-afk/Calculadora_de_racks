using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-88 (ADR-0087): the versioned persistence DTO of a rigid FRAME, in the slot <c>SteelFrame</c> of the design wrapper. It keeps the INTENTION: what the user gave of the span and of
    /// the height, the two columns and the beam, each one whole. The length of the beam, the heights of the columns, whether their joints agree, the views and the BOM are computed from it
    /// and never stored.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN, as <see cref="SteelColumnDocument"/>: nullable, and unreadable when a required field is missing.
    /// The columns and the beam are the documents of the loose ones, which are frozen too. A guard test fills every property and reads it back.</para>
    ///
    /// <para><b>Major 1 is never read.</b> It was only of a trial build that made the joints in the frame (D-80): its columns and its beam did not have them, so reading it would lose
    /// them without a word.</para>
    /// </summary>
    public sealed class SteelFrameDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "2.0";

        public string SchemaVersion { get; set; }

        public string Name { get; set; }

        public double? Span { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelFrameSpanMode? SpanMode { get; set; }

        public double? Height { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelFrameHeightMode? HeightMode { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateName { get; set; }

        public SteelFrameContentDocument Content { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a frame; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static SteelFrameDocument FromDomain(SteelFrame frame, SteelFrameDocument source = null)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            return new SteelFrameDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = frame.Name,
                Span = frame.Span,
                SpanMode = frame.SpanMode,
                Height = frame.Height,
                HeightMode = frame.HeightMode,
                TemplateId = frame.TemplateId,
                TemplateName = frame.TemplateName,
                Content = SteelFrameContentDocument.FromDomain(frame.Content),
            };
        }

        /// <summary>That version is the one of the trial build, or none.</summary>
        internal static bool IsOfTrial(string version) => string.IsNullOrWhiteSpace(version) || version.Trim() == "1" || version.Trim().StartsWith("1.", StringComparison.Ordinal);

        /// <summary>The frame this document describes; a required field missing throws <see cref="InvalidOperationException"/>, and so does one of the trial build.</summary>
        public SteelFrame ToDomain() => IsOfTrial(SchemaVersion) ? throw new InvalidOperationException("Este marco es de una versión de prueba de RackCad, que hacía las uniones de otra manera: no se lee. Hazlo de nuevo.") : new SteelFrame
        {
            Name = Name ?? string.Empty,
            Span = Needed(Span, nameof(Span)),
            SpanMode = Known(SpanMode, nameof(SpanMode)),
            Height = Needed(Height, nameof(Height)),
            HeightMode = Known(HeightMode, nameof(HeightMode)),
            TemplateId = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateId.Trim(),
            TemplateName = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateName,
            Content = Part(Content, nameof(Content)).ToDomain(nameof(Content) + "."),
        };

        /// <summary>A content as text: two that are written the same are the same.</summary>
        internal static string TextOf(SteelFrameContent content) => JsonSerializer.Serialize(SteelFrameContentDocument.FromDomain(content));

        internal static InvalidOperationException Missing(string field) => new InvalidOperationException("Los datos del marco no tienen el campo «" + field + "»: no se leen.");

        internal static T Needed<T>(T? value, string where) where T : struct => value ?? throw Missing(where);

        internal static T Part<T>(T value, string where) where T : class => value ?? throw Missing(where);

        internal static string Id(string value, string where) => string.IsNullOrWhiteSpace(value) ? throw Missing(where) : value.Trim();

        internal static T Known<T>(T? value, string where) where T : struct, Enum
        {
            var known = Needed(value, where);
            if (!Enum.IsDefined(typeof(T), known)) throw new InvalidOperationException("Los datos del marco tienen en «" + where + "» un valor que esta versión no conoce: no se leen.");
            return known;
        }
    }

    /// <summary>I-88: what a frame shares with the ones of its template. Its names on disk are FROZEN, as those of every document of this file.</summary>
    public sealed class SteelFrameContentDocument
    {
        public SteelFrameSideDocument Left { get; set; }

        public SteelFrameSideDocument Right { get; set; }

        public SteelBeamContentDocument Beam { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BeamTemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BeamTemplateName { get; set; }

        /// <summary>Only written when the beam was changed for this frame: what its template had.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelBeamContentDocument BeamAsTaken { get; set; }

        internal static SteelFrameContentDocument FromDomain(SteelFrameContent one) => one == null ? null : new SteelFrameContentDocument
        {
            Left = SteelFrameSideDocument.FromDomain(one.Left), Right = SteelFrameSideDocument.FromDomain(one.Right), Beam = SteelBeamContentDocument.FromDomain(one.Beam),
            BeamTemplateId = one.BeamTemplateId, BeamTemplateName = one.BeamTemplateName, BeamAsTaken = one.BeamAsTaken == null ? null : SteelBeamContentDocument.FromDomain(one.BeamAsTaken),
        };

        internal SteelFrameContent ToDomain(string where) => new SteelFrameContent
        {
            Left = SteelFrameDocument.Part(Left, where + nameof(Left)).ToDomain(where + nameof(Left) + "."),
            Right = SteelFrameDocument.Part(Right, where + nameof(Right)).ToDomain(where + nameof(Right) + "."),
            Beam = SteelFrameDocument.Part(Beam, where + nameof(Beam)).ToDomain(where + nameof(Beam) + "."),
            BeamTemplateId = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateId.Trim(),
            BeamTemplateName = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateName,
            BeamAsTaken = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamAsTaken?.ToDomain(where + nameof(BeamAsTaken) + "."),
        };
    }

    /// <summary>I-88: a side of a frame: its column, and how much it goes on over the beam when the column does not say it.</summary>
    public sealed class SteelFrameSideDocument
    {
        public SteelColumnContentDocument Column { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ColumnTemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ColumnTemplateName { get; set; }

        /// <summary>Only written when the column was changed for this frame: what its template had.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnContentDocument ColumnAsTaken { get; set; }

        public double? Above { get; set; }

        internal static SteelFrameSideDocument FromDomain(SteelFrameSide one) => one == null ? null : new SteelFrameSideDocument
        {
            Column = SteelColumnContentDocument.FromDomain(one.Column), ColumnTemplateId = one.ColumnTemplateId, ColumnTemplateName = one.ColumnTemplateName,
            ColumnAsTaken = one.ColumnAsTaken == null ? null : SteelColumnContentDocument.FromDomain(one.ColumnAsTaken), Above = one.Above,
        };

        internal SteelFrameSide ToDomain(string where) => new SteelFrameSide
        {
            Column = SteelFrameDocument.Part(Column, where + nameof(Column)).ToDomain(where + nameof(Column) + "."),
            ColumnTemplateId = string.IsNullOrWhiteSpace(ColumnTemplateId) ? null : ColumnTemplateId.Trim(),
            ColumnTemplateName = string.IsNullOrWhiteSpace(ColumnTemplateId) ? null : ColumnTemplateName,
            ColumnAsTaken = string.IsNullOrWhiteSpace(ColumnTemplateId) ? null : ColumnAsTaken?.ToDomain(where + nameof(ColumnAsTaken) + "."),
            Above = SteelFrameDocument.Needed(Above, where + nameof(Above)),
        };
    }

    /// <summary>I-88 (ADR-0087): a template of frames in the register of the drawing (<see cref="DrawingTemplatesDocument.Marcos"/>).</summary>
    public sealed class SteelFrameTemplateDocument
    {
        public string SchemaVersion { get; set; }

        public string Id { get; set; }

        public string Name { get; set; }

        public SteelFrameContentDocument Content { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        internal static SteelFrameTemplateDocument FromDomain(SteelFrameTemplate template, SteelFrameTemplateDocument source) => new SteelFrameTemplateDocument
        {
            SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, SteelFrameDocument.CurrentSchemaVersion),
            ExtensionData = source?.ExtensionData,
            Id = template.Id,
            Name = template.Name,
            Content = SteelFrameContentDocument.FromDomain(template.Content),
        };

        internal SteelFrameTemplate ToDomain()
        {
            SchemaGuard.CheckReadable(SchemaVersion, SteelFrameDocument.CurrentSchemaVersion, "La plantilla de marco");
            return new SteelFrameTemplate(SteelFrameDocument.Id(Id, nameof(Id)), SteelFrameDocument.Id(Name, nameof(Name)), SteelFrameDocument.Part(Content, nameof(Content)).ToDomain(nameof(Content) + "."));
        }
    }
}
