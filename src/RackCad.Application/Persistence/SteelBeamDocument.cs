using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-88 (ADR-0085): the versioned persistence DTO of a loose steel BEAM, in the slot <c>SteelBeam</c> of the design wrapper. It keeps the INTENTION: the cut length, the
    /// automatic measures of a stiffener, the views and the BOM are computed from it and never stored.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN. A guard test fills every property with a value of its own and reads it back, so a field added
    /// and forgotten here fails the build.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A required field missing makes the document unreadable (<see cref="ToDomain"/> throws), never a beam of zeros. A field whose absence
    /// says something (an automatic width, no holes, no template) is not written when it has nothing. The unknown fields of the beam itself survive a load and save; the ones
    /// deeper inside do not (I-11 is not recursive): a later version that adds one there has to raise the MAJOR.</para>
    /// </summary>
    public sealed class SteelBeamDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; }

        public string Name { get; set; }

        public double? Length { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateName { get; set; }

        public SteelBeamContentDocument Content { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a beam; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static SteelBeamDocument FromDomain(SteelBeam beam, SteelBeamDocument source = null)
        {
            if (beam == null) throw new ArgumentNullException(nameof(beam));
            return new SteelBeamDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = beam.Name,
                Length = beam.Length,
                TemplateId = beam.TemplateId,
                TemplateName = beam.TemplateName,
                Content = SteelBeamContentDocument.FromDomain(beam.Content),
            };
        }

        /// <summary>The beam this document describes; a required field missing throws <see cref="InvalidOperationException"/>.</summary>
        public SteelBeam ToDomain() => new SteelBeam
        {
            Name = Name ?? string.Empty,
            Length = Length ?? throw Missing(nameof(Length)),
            TemplateId = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateId.Trim(),
            TemplateName = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateName,
            Content = (Content ?? throw Missing(nameof(Content))).ToDomain(nameof(Content) + "."),
        };

        /// <summary>The content of a beam as one text: the same content always gives the same one.</summary>
        internal static string TextOf(SteelBeamContent content) => JsonSerializer.Serialize(SteelBeamContentDocument.FromDomain(content));

        internal static InvalidOperationException Missing(string field) => new InvalidOperationException("Los datos de la viga no tienen el campo «" + field + "»: no se leen.");

        internal static T Known<T>(T? value, string where) where T : struct, Enum
        {
            var known = value ?? throw Missing(where);
            if (!Enum.IsDefined(typeof(T), known)) throw new InvalidOperationException("Los datos de la viga tienen en «" + where + "» un valor que esta versión no conoce: no se leen.");
            return known;
        }

        internal static IReadOnlyList<TOut> Each<TIn, TOut>(IReadOnlyList<TIn> items, string name, Func<TIn, string, TOut> read) where TIn : class
        {
            if (items == null) throw Missing(name);
            return items.Select((item, at) => read(item ?? throw Missing(name + "[" + at + "]"), name + "[" + at + "].")).ToArray();
        }
    }

    /// <summary>I-88: what a beam shares with the ones of its template. Its names on disk are FROZEN, as those of every document of this file.</summary>
    public sealed class SteelBeamContentDocument
    {
        public string SectionId { get; set; }

        public int? Rotation { get; set; }

        public bool? Mirrored { get; set; }

        public SteelBeamEndDocument Left { get; set; }

        public SteelBeamEndDocument Right { get; set; }

        public List<SteelBeamStiffenerDocument> Stiffeners { get; set; }

        public List<SteelBeamGussetDocument> Gussets { get; set; }

        public List<SteelBeamHoleGroupDocument> HoleGroups { get; set; }

        public double? CopeRadius { get; set; }

        internal static SteelBeamContentDocument FromDomain(SteelBeamContent content) => new SteelBeamContentDocument
        {
            SectionId = content.SectionId,
            Rotation = content.Rotation,
            Mirrored = content.Mirrored,
            Left = SteelBeamEndDocument.FromDomain(content.Left),
            Right = SteelBeamEndDocument.FromDomain(content.Right),
            Stiffeners = content.Stiffeners.Select(SteelBeamStiffenerDocument.FromDomain).ToList(),
            Gussets = content.Gussets.Select(SteelBeamGussetDocument.FromDomain).ToList(),
            HoleGroups = content.HoleGroups.Select(SteelBeamHoleGroupDocument.FromDomain).ToList(),
            CopeRadius = content.CopeRadius,
        };

        internal SteelBeamContent ToDomain(string where) => new SteelBeamContent
        {
            SectionId = string.IsNullOrWhiteSpace(SectionId) ? throw SteelBeamDocument.Missing(where + nameof(SectionId)) : SectionId.Trim(),
            Rotation = Rotation ?? throw SteelBeamDocument.Missing(where + nameof(Rotation)),
            Mirrored = Mirrored ?? throw SteelBeamDocument.Missing(where + nameof(Mirrored)),
            Left = (Left ?? throw SteelBeamDocument.Missing(where + nameof(Left))).ToDomain(where + nameof(Left) + "."),
            Right = (Right ?? throw SteelBeamDocument.Missing(where + nameof(Right))).ToDomain(where + nameof(Right) + "."),
            Stiffeners = SteelBeamDocument.Each(Stiffeners, where + nameof(Stiffeners), (one, at) => one.ToDomain(at)),
            Gussets = SteelBeamDocument.Each(Gussets, where + nameof(Gussets), (one, at) => one.ToDomain(at)),
            HoleGroups = SteelBeamDocument.Each(HoleGroups, where + nameof(HoleGroups), (one, at) => one.ToDomain(at)),
            CopeRadius = CopeRadius ?? throw SteelBeamDocument.Missing(where + nameof(CopeRadius)),
        };
    }

    /// <summary>I-88: an end of a beam, with its plate or its angles; the fields <c>…Cope…</c> are absent where nothing was cut.</summary>
    public sealed class SteelBeamEndDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamEndKind? Kind { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelBeamPlateDocument Plate { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelBeamWebAnglesDocument Angles { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? TopCopeLength { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? TopCopeDepth { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? BottomCopeLength { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? BottomCopeDepth { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ReceivingSectionId { get; set; }

        internal static SteelBeamEndDocument FromDomain(SteelBeamEnd end) => new SteelBeamEndDocument
        {
            Kind = end.Kind,
            Plate = SteelBeamPlateDocument.FromDomain(end.Plate),
            Angles = SteelBeamWebAnglesDocument.FromDomain(end.Angles),
            TopCopeLength = end.TopCope?.Length,
            TopCopeDepth = end.TopCope?.Depth,
            BottomCopeLength = end.BottomCope?.Length,
            BottomCopeDepth = end.BottomCope?.Depth,
            ReceivingSectionId = end.ReceivingSectionId,
        };

        internal SteelBeamEnd ToDomain(string where)
        {
            var kind = SteelBeamDocument.Known(Kind, where + nameof(Kind));
            if (kind is SteelBeamEndKind.EndPlate or SteelBeamEndKind.BearingPlate && Plate == null) throw SteelBeamDocument.Missing(where + nameof(Plate));
            if (kind == SteelBeamEndKind.WebAngles && Angles == null) throw SteelBeamDocument.Missing(where + nameof(Angles));
            if (TopCopeDepth != null && TopCopeLength == null) throw SteelBeamDocument.Missing(where + nameof(TopCopeLength));
            if (BottomCopeDepth != null && BottomCopeLength == null) throw SteelBeamDocument.Missing(where + nameof(BottomCopeLength));
            return new SteelBeamEnd(kind, Plate?.ToDomain(where + nameof(Plate) + "."), Angles?.ToDomain(where + nameof(Angles) + "."))
            {
                TopCope = TopCopeLength is double top ? new SteelBeamCope(top, TopCopeDepth ?? throw SteelBeamDocument.Missing(where + nameof(TopCopeDepth))) : null,
                BottomCope = BottomCopeLength is double bottom ? new SteelBeamCope(bottom, BottomCopeDepth ?? throw SteelBeamDocument.Missing(where + nameof(BottomCopeDepth))) : null,
                ReceivingSectionId = string.IsNullOrWhiteSpace(ReceivingSectionId) ? null : ReceivingSectionId.Trim(),
            };
        }
    }

    /// <summary>I-88: the connection angles of an end; <c>Top</c> is absent when they are centred.</summary>
    public sealed class SteelBeamWebAnglesDocument
    {
        public string SectionId { get; set; }

        public bool? LongLegOnWeb { get; set; }

        public bool? AtBothSides { get; set; }

        public double? Height { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Top { get; set; }

        public double? Setback { get; set; }

        public bool? IsBolted { get; set; }

        public double? HoleDiameter { get; set; }

        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? FirstRow { get; set; }

        public double? WebGage { get; set; }

        public double? OtherGage { get; set; }

        internal static SteelBeamWebAnglesDocument FromDomain(SteelBeamWebAngles angles) => angles == null ? null : new SteelBeamWebAnglesDocument
        {
            SectionId = angles.SectionId, LongLegOnWeb = angles.LongLegOnWeb, AtBothSides = angles.AtBothSides, Height = angles.Height, Top = angles.Top, Setback = angles.Setback, IsBolted = angles.IsBolted,
            HoleDiameter = angles.HoleDiameter, Rows = angles.Rows, Pitch = angles.Pitch, FirstRow = angles.FirstRow, WebGage = angles.WebGage, OtherGage = angles.OtherGage,
        };

        internal SteelBeamWebAngles ToDomain(string where) => new SteelBeamWebAngles
        {
            SectionId = string.IsNullOrWhiteSpace(SectionId) ? throw SteelBeamDocument.Missing(where + nameof(SectionId)) : SectionId.Trim(),
            LongLegOnWeb = LongLegOnWeb ?? throw SteelBeamDocument.Missing(where + nameof(LongLegOnWeb)),
            AtBothSides = AtBothSides ?? throw SteelBeamDocument.Missing(where + nameof(AtBothSides)),
            Height = Height ?? throw SteelBeamDocument.Missing(where + nameof(Height)),
            Top = Top,
            Setback = Setback ?? throw SteelBeamDocument.Missing(where + nameof(Setback)),
            IsBolted = IsBolted ?? throw SteelBeamDocument.Missing(where + nameof(IsBolted)),
            HoleDiameter = HoleDiameter ?? throw SteelBeamDocument.Missing(where + nameof(HoleDiameter)),
            Rows = Rows ?? throw SteelBeamDocument.Missing(where + nameof(Rows)),
            Pitch = Pitch ?? throw SteelBeamDocument.Missing(where + nameof(Pitch)),
            FirstRow = FirstRow ?? throw SteelBeamDocument.Missing(where + nameof(FirstRow)),
            WebGage = WebGage ?? throw SteelBeamDocument.Missing(where + nameof(WebGage)),
            OtherGage = OtherGage ?? throw SteelBeamDocument.Missing(where + nameof(OtherGage)),
        };
    }

    /// <summary>I-88: a plate and its holes; the fields <c>Hole…</c> are absent when it has none.</summary>
    public sealed class SteelBeamPlateDocument
    {
        public double? Width { get; set; }

        public double? Height { get; set; }

        public double? Thickness { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamPlateHeight? HeightMode { get; set; }

        public double? HeightOffset { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamShift? Shift { get; set; }

        public double? ShiftOffset { get; set; }

        public double? FromEnd { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? HoleRows { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? HoleColumns { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HolePitch { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleGage { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleFirstRow { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleLowerRow { get; set; }

        internal static SteelBeamPlateDocument FromDomain(SteelBeamPlate plate) => plate == null ? null : new SteelBeamPlateDocument
        {
            Width = plate.Width,
            Height = plate.Height,
            Thickness = plate.Thickness,
            HeightMode = plate.HeightMode,
            HeightOffset = plate.HeightOffset,
            Shift = plate.Shift,
            ShiftOffset = plate.ShiftOffset,
            FromEnd = plate.FromEnd,
            HoleDiameter = plate.Holes?.Diameter,
            HoleRows = plate.Holes?.Rows,
            HoleColumns = plate.Holes?.Columns,
            HolePitch = plate.Holes?.Pitch,
            HoleGage = plate.Holes?.Gage,
            HoleFirstRow = plate.Holes?.FirstRow,
            HoleLowerRow = plate.Holes?.LowerRow,
        };

        internal SteelBeamPlate ToDomain(string where) => new SteelBeamPlate
        {
            Width = Width ?? throw SteelBeamDocument.Missing(where + nameof(Width)),
            Height = Height ?? throw SteelBeamDocument.Missing(where + nameof(Height)),
            Thickness = Thickness ?? throw SteelBeamDocument.Missing(where + nameof(Thickness)),
            HeightMode = SteelBeamDocument.Known(HeightMode, where + nameof(HeightMode)),
            HeightOffset = HeightOffset ?? throw SteelBeamDocument.Missing(where + nameof(HeightOffset)),
            Shift = SteelBeamDocument.Known(Shift, where + nameof(Shift)),
            ShiftOffset = ShiftOffset ?? throw SteelBeamDocument.Missing(where + nameof(ShiftOffset)),
            FromEnd = FromEnd ?? throw SteelBeamDocument.Missing(where + nameof(FromEnd)),
            Holes = HoleDiameter is not double diameter ? (HoleRows ?? HoleColumns ?? HolePitch ?? HoleGage ?? HoleFirstRow ?? HoleLowerRow) == null ? null : throw SteelBeamDocument.Missing(where + nameof(HoleDiameter)) : new SteelBeamHoles(diameter,
                HoleRows ?? throw SteelBeamDocument.Missing(where + nameof(HoleRows)), HoleColumns ?? throw SteelBeamDocument.Missing(where + nameof(HoleColumns)),
                HolePitch ?? throw SteelBeamDocument.Missing(where + nameof(HolePitch)), HoleGage ?? throw SteelBeamDocument.Missing(where + nameof(HoleGage)), HoleFirstRow, HoleLowerRow),
        };
    }

    /// <summary>I-88: a group of stiffeners; <c>Width</c> and <c>Height</c> are absent when they follow the section.</summary>
    public sealed class SteelBeamStiffenerDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamFrom? From { get; set; }

        public double? At { get; set; }

        public int? Count { get; set; }

        public double? Spacing { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamStiffenerSides? Sides { get; set; }

        public double? Thickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Width { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Height { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamFlange? Against { get; set; }

        public double? Clip { get; set; }

        internal static SteelBeamStiffenerDocument FromDomain(SteelBeamStiffener one) => new SteelBeamStiffenerDocument
        {
            From = one.From, At = one.At, Count = one.Count, Spacing = one.Spacing, Sides = one.Sides, Thickness = one.Thickness, Width = one.Width, Height = one.Height, Against = one.Against, Clip = one.Clip,
        };

        internal SteelBeamStiffener ToDomain(string where) => new SteelBeamStiffener
        {
            From = SteelBeamDocument.Known(From, where + nameof(From)),
            At = At ?? throw SteelBeamDocument.Missing(where + nameof(At)),
            Count = Count ?? throw SteelBeamDocument.Missing(where + nameof(Count)),
            Spacing = Spacing ?? throw SteelBeamDocument.Missing(where + nameof(Spacing)),
            Sides = SteelBeamDocument.Known(Sides, where + nameof(Sides)),
            Thickness = Thickness ?? throw SteelBeamDocument.Missing(where + nameof(Thickness)),
            Width = Width,
            Height = Height,
            Against = SteelBeamDocument.Known(Against, where + nameof(Against)),
            Clip = Clip ?? throw SteelBeamDocument.Missing(where + nameof(Clip)),
        };
    }

    /// <summary>I-88: a group of gussets.</summary>
    public sealed class SteelBeamGussetDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamGussetEnds? Ends { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamGussetPlace? Place { get; set; }

        public int? Count { get; set; }

        public double? Spacing { get; set; }

        public double? Thickness { get; set; }

        public double? Along { get; set; }

        public double? Tall { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? PlateThickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? PlateWidth { get; set; }

        internal static SteelBeamGussetDocument FromDomain(SteelBeamGusset one) => new SteelBeamGussetDocument
        {
            Ends = one.Ends, Place = one.Place, Count = one.Count, Spacing = one.Spacing, Thickness = one.Thickness, Along = one.Along, Tall = one.Tall,
            PlateThickness = one.Plate?.Thickness, PlateWidth = one.Plate?.Width,
        };

        internal SteelBeamGusset ToDomain(string where) => new SteelBeamGusset
        {
            Ends = SteelBeamDocument.Known(Ends, where + nameof(Ends)),
            Place = SteelBeamDocument.Known(Place, where + nameof(Place)),
            Count = Count ?? throw SteelBeamDocument.Missing(where + nameof(Count)),
            Spacing = Spacing ?? throw SteelBeamDocument.Missing(where + nameof(Spacing)),
            Thickness = Thickness ?? throw SteelBeamDocument.Missing(where + nameof(Thickness)),
            Along = Along ?? throw SteelBeamDocument.Missing(where + nameof(Along)),
            Tall = Tall ?? throw SteelBeamDocument.Missing(where + nameof(Tall)),
            Plate = PlateThickness is double thickness ? new SteelBeamGussetPlate(thickness, PlateWidth) : PlateWidth == null ? null : throw SteelBeamDocument.Missing(where + nameof(PlateThickness)),
        };
    }

    /// <summary>I-88: a group of holes; <c>SlotLength</c> is absent in a round one and <c>Top</c> when it is centred.</summary>
    public sealed class SteelBeamHoleGroupDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamHolePlace? Place { get; set; }

        public double? Diameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? SlotLength { get; set; }

        public int? Rows { get; set; }

        public int? Columns { get; set; }

        public double? RowSpacing { get; set; }

        public double? ColumnSpacing { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelBeamFrom? From { get; set; }

        public double? At { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Top { get; set; }

        public int? Count { get; set; }

        public double? Every { get; set; }

        internal static SteelBeamHoleGroupDocument FromDomain(SteelBeamHoleGroup one) => new SteelBeamHoleGroupDocument
        {
            Place = one.Place, Diameter = one.Diameter, SlotLength = one.SlotLength, Rows = one.Rows, Columns = one.Columns, RowSpacing = one.RowSpacing, ColumnSpacing = one.ColumnSpacing,
            From = one.From, At = one.At, Top = one.Top, Count = one.Count, Every = one.Every,
        };

        internal SteelBeamHoleGroup ToDomain(string where) => new SteelBeamHoleGroup
        {
            Place = SteelBeamDocument.Known(Place, where + nameof(Place)),
            Diameter = Diameter ?? throw SteelBeamDocument.Missing(where + nameof(Diameter)),
            SlotLength = SlotLength,
            Rows = Rows ?? throw SteelBeamDocument.Missing(where + nameof(Rows)),
            Columns = Columns ?? throw SteelBeamDocument.Missing(where + nameof(Columns)),
            RowSpacing = RowSpacing ?? throw SteelBeamDocument.Missing(where + nameof(RowSpacing)),
            ColumnSpacing = ColumnSpacing ?? throw SteelBeamDocument.Missing(where + nameof(ColumnSpacing)),
            From = SteelBeamDocument.Known(From, where + nameof(From)),
            At = At ?? throw SteelBeamDocument.Missing(where + nameof(At)),
            Top = Top,
            Count = Count ?? throw SteelBeamDocument.Missing(where + nameof(Count)),
            Every = Every ?? throw SteelBeamDocument.Missing(where + nameof(Every)),
        };
    }

    /// <summary>I-88 (ADR-0085 §6): a template of beams in the register of the drawing (<see cref="DrawingTemplatesDocument.Vigas"/>).</summary>
    public sealed class SteelBeamTemplateDocument
    {
        public string SchemaVersion { get; set; }

        public string Id { get; set; }

        public string Name { get; set; }

        public SteelBeamContentDocument Content { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        internal static SteelBeamTemplateDocument FromDomain(SteelBeamTemplate template, SteelBeamTemplateDocument source) => new SteelBeamTemplateDocument
        {
            SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, SteelBeamDocument.CurrentSchemaVersion),
            ExtensionData = source?.ExtensionData,
            Id = template.Id,
            Name = template.Name,
            Content = SteelBeamContentDocument.FromDomain(template.Content),
        };

        internal SteelBeamTemplate ToDomain()
        {
            SchemaGuard.CheckReadable(SchemaVersion, SteelBeamDocument.CurrentSchemaVersion, "La plantilla de viga");
            return new SteelBeamTemplate(string.IsNullOrWhiteSpace(Id) ? throw SteelBeamDocument.Missing(nameof(Id)) : Id.Trim(),
                string.IsNullOrWhiteSpace(Name) ? throw SteelBeamDocument.Missing(nameof(Name)) : Name.Trim(),
                (Content ?? throw SteelBeamDocument.Missing(nameof(Content))).ToDomain(nameof(Content) + "."));
        }
    }
}
