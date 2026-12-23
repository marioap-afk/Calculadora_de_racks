using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-88 (ADR-0086): the versioned persistence DTO of a loose steel COLUMN, in the slot <c>SteelColumn</c> of the design wrapper. It keeps the INTENTION: the cut length, the
    /// heights that come from a beam, its holes, the views and the BOM are computed from it and never stored. A beam that arrives is stored whole, as the column has it.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN. A guard test fills every property with a value of its own and reads it back, so a field added
    /// and forgotten here fails the build.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A required field missing makes the document unreadable (<see cref="ToDomain"/> throws), never a column of zeros. A field whose
    /// absence says something (no base plate, no holes, no template) is not written when it has nothing. The unknown fields of the column itself survive a load and save; the ones
    /// deeper inside do not (I-11 is not recursive): a later version that adds one there has to raise the MAJOR.</para>
    /// </summary>
    public sealed class SteelColumnDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; }

        public string Name { get; set; }

        public double? Height { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateName { get; set; }

        public SteelColumnContentDocument Content { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a column; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static SteelColumnDocument FromDomain(SteelColumn column, SteelColumnDocument source = null)
        {
            if (column == null) throw new ArgumentNullException(nameof(column));
            return new SteelColumnDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = column.Name,
                Height = column.Height,
                TemplateId = column.TemplateId,
                TemplateName = column.TemplateName,
                Content = SteelColumnContentDocument.FromDomain(column.Content),
            };
        }

        /// <summary>The column this document describes; a required field missing throws <see cref="InvalidOperationException"/>.</summary>
        public SteelColumn ToDomain() => new SteelColumn
        {
            Name = Name ?? string.Empty,
            Height = Needed(Height, nameof(Height)),
            TemplateId = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateId.Trim(),
            TemplateName = string.IsNullOrWhiteSpace(TemplateId) ? null : TemplateName,
            Content = Part(Content, nameof(Content)).ToDomain(nameof(Content) + "."),
        };

        internal static InvalidOperationException Missing(string field) => new InvalidOperationException("Los datos de la columna no tienen el campo «" + field + "»: no se leen.");

        internal static T Needed<T>(T? value, string where) where T : struct => value ?? throw Missing(where);

        internal static T Part<T>(T value, string where) where T : class => value ?? throw Missing(where);

        internal static string Id(string value, string where) => string.IsNullOrWhiteSpace(value) ? throw Missing(where) : value.Trim();

        internal static T Known<T>(T? value, string where) where T : struct, Enum
        {
            var known = Needed(value, where);
            if (!Enum.IsDefined(typeof(T), known)) throw new InvalidOperationException("Los datos de la columna tienen en «" + where + "» un valor que esta versión no conoce: no se leen.");
            return known;
        }

        internal static IReadOnlyList<TOut> Each<TIn, TOut>(IReadOnlyList<TIn> items, string name, Func<TIn, string, TOut> read) where TIn : class
        {
            if (items == null) throw Missing(name);
            return items.Select((item, at) => read(item ?? throw Missing(name + "[" + at + "]"), name + "[" + at + "].")).ToArray();
        }
    }

    /// <summary>I-88: what a column shares with the ones of its template. Its names on disk are FROZEN, as those of every document of this file.</summary>
    public sealed class SteelColumnContentDocument
    {
        public string SectionId { get; set; }

        public int? Rotation { get; set; }

        public bool? Mirrored { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnBasePlateDocument Base { get; set; }

        public List<SteelColumnGussetDocument> Gussets { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnCapDocument Cap { get; set; }

        public List<SteelColumnArrivalDocument> Arrivals { get; set; }

        public List<SteelColumnStiffenerDocument> Stiffeners { get; set; }

        public List<SteelColumnHoleGroupDocument> HoleGroups { get; set; }

        internal static SteelColumnContentDocument FromDomain(SteelColumnContent content) => new SteelColumnContentDocument
        {
            SectionId = content.SectionId,
            Rotation = content.Rotation,
            Mirrored = content.Mirrored,
            Base = SteelColumnBasePlateDocument.FromDomain(content.Base),
            Gussets = content.Gussets.Select(SteelColumnGussetDocument.FromDomain).ToList(),
            Cap = SteelColumnCapDocument.FromDomain(content.Cap),
            Arrivals = content.Arrivals.Select(SteelColumnArrivalDocument.FromDomain).ToList(),
            Stiffeners = content.Stiffeners.Select(SteelColumnStiffenerDocument.FromDomain).ToList(),
            HoleGroups = content.HoleGroups.Select(SteelColumnHoleGroupDocument.FromDomain).ToList(),
        };

        internal SteelColumnContent ToDomain(string where) => new SteelColumnContent
        {
            SectionId = SteelColumnDocument.Id(SectionId, where + nameof(SectionId)),
            Rotation = SteelColumnDocument.Needed(Rotation, where + nameof(Rotation)),
            Mirrored = SteelColumnDocument.Needed(Mirrored, where + nameof(Mirrored)),
            Base = Base?.ToDomain(where + nameof(Base) + "."),
            Gussets = SteelColumnDocument.Each(Gussets, where + nameof(Gussets), (one, at) => one.ToDomain(at)),
            Cap = Cap?.ToDomain(where + nameof(Cap) + "."),
            Arrivals = SteelColumnDocument.Each(Arrivals, where + nameof(Arrivals), (one, at) => one.ToDomain(at)),
            Stiffeners = SteelColumnDocument.Each(Stiffeners, where + nameof(Stiffeners), (one, at) => one.ToDomain(at)),
            HoleGroups = SteelColumnDocument.Each(HoleGroups, where + nameof(HoleGroups), (one, at) => one.ToDomain(at)),
        };
    }

    /// <summary>I-88: the base plate and its anchors; <c>HoleDiameter</c> is absent when it is the one of the table, <c>AnchorsDrawn</c> when they are drawn, and the fields <c>GroutHole…</c> when it has none.</summary>
    public sealed class SteelColumnBasePlateDocument
    {
        public double? Width { get; set; }

        public double? Depth { get; set; }

        public double? Thickness { get; set; }

        public double? MoveX { get; set; }

        public double? MoveZ { get; set; }

        public double? AnchorDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleDiameter { get; set; }

        public int? AnchorsAcross { get; set; }

        public int? AnchorsDeep { get; set; }

        public bool? OnlyAround { get; set; }

        public double? EdgeX { get; set; }

        public double? EdgeZ { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AnchorsDrawn { get; set; }

        public double? Grout { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? GroutHoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? GroutHoleX { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? GroutHoleZ { get; set; }

        internal static SteelColumnBasePlateDocument FromDomain(SteelColumnBasePlate plate) => plate == null ? null : new SteelColumnBasePlateDocument
        {
            Width = plate.Width, Depth = plate.Depth, Thickness = plate.Thickness, MoveX = plate.MoveX, MoveZ = plate.MoveZ, AnchorDiameter = plate.AnchorDiameter, HoleDiameter = plate.HoleDiameter,
            AnchorsAcross = plate.AnchorsAcross, AnchorsDeep = plate.AnchorsDeep, OnlyAround = plate.OnlyAround, EdgeX = plate.EdgeX, EdgeZ = plate.EdgeZ, AnchorsDrawn = plate.AnchorsDrawn ? null : false,
            Grout = plate.Grout, GroutHoleDiameter = plate.GroutHole?.Diameter, GroutHoleX = plate.GroutHole?.X, GroutHoleZ = plate.GroutHole?.Z,
        };

        internal SteelColumnBasePlate ToDomain(string where) => new SteelColumnBasePlate
        {
            Width = SteelColumnDocument.Needed(Width, where + nameof(Width)),
            Depth = SteelColumnDocument.Needed(Depth, where + nameof(Depth)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            MoveX = SteelColumnDocument.Needed(MoveX, where + nameof(MoveX)),
            MoveZ = SteelColumnDocument.Needed(MoveZ, where + nameof(MoveZ)),
            AnchorDiameter = SteelColumnDocument.Needed(AnchorDiameter, where + nameof(AnchorDiameter)),
            HoleDiameter = HoleDiameter,
            AnchorsAcross = SteelColumnDocument.Needed(AnchorsAcross, where + nameof(AnchorsAcross)),
            AnchorsDeep = SteelColumnDocument.Needed(AnchorsDeep, where + nameof(AnchorsDeep)),
            OnlyAround = SteelColumnDocument.Needed(OnlyAround, where + nameof(OnlyAround)),
            EdgeX = SteelColumnDocument.Needed(EdgeX, where + nameof(EdgeX)),
            EdgeZ = SteelColumnDocument.Needed(EdgeZ, where + nameof(EdgeZ)),
            AnchorsDrawn = AnchorsDrawn ?? true,
            Grout = SteelColumnDocument.Needed(Grout, where + nameof(Grout)),
            GroutHole = (GroutHoleDiameter ?? GroutHoleX ?? GroutHoleZ) == null ? null : new SteelColumnGroutHole(SteelColumnDocument.Needed(GroutHoleDiameter, where + nameof(GroutHoleDiameter)),
                SteelColumnDocument.Needed(GroutHoleX, where + nameof(GroutHoleX)), SteelColumnDocument.Needed(GroutHoleZ, where + nameof(GroutHoleZ))),
        };
    }

    /// <summary>I-88: a group of gussets of the base.</summary>
    public sealed class SteelColumnGussetDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnPlace? Place { get; set; }

        public int? Count { get; set; }

        public double? Spacing { get; set; }

        public double? Thickness { get; set; }

        public double? Along { get; set; }

        public double? Tall { get; set; }

        public double? Clip { get; set; }

        /// <summary>Written only by the ones under the cap.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AtTop { get; set; }

        internal static SteelColumnGussetDocument FromDomain(SteelColumnGusset one) => new SteelColumnGussetDocument
        {
            AtTop = one.IsAtTop ? true : null, Place = one.Place, Count = one.Count, Spacing = one.Spacing, Thickness = one.Thickness, Along = one.Along, Tall = one.Tall, Clip = one.Clip,
        };

        internal SteelColumnGusset ToDomain(string where) => new SteelColumnGusset
        {
            IsAtTop = AtTop ?? false,
            Place = SteelColumnDocument.Known(Place, where + nameof(Place)),
            Count = SteelColumnDocument.Needed(Count, where + nameof(Count)),
            Spacing = SteelColumnDocument.Needed(Spacing, where + nameof(Spacing)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            Along = SteelColumnDocument.Needed(Along, where + nameof(Along)),
            Tall = SteelColumnDocument.Needed(Tall, where + nameof(Tall)),
            Clip = SteelColumnDocument.Needed(Clip, where + nameof(Clip)),
        };
    }

    /// <summary>I-88: the cap; the fields <c>Hole…</c> are absent when it has none.</summary>
    public sealed class SteelColumnCapDocument
    {
        public double? Width { get; set; }

        public double? Depth { get; set; }

        public double? Thickness { get; set; }

        public double? MoveX { get; set; }

        public double? MoveZ { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? HolesAcross { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? HolesDeep { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleSpacingX { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? HoleSpacingZ { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BeamSectionId { get; set; }

        public bool? BeamRunsDeep { get; set; }

        internal static SteelColumnCapDocument FromDomain(SteelColumnCap cap) => cap == null ? null : new SteelColumnCapDocument
        {
            Width = cap.Width, Depth = cap.Depth, Thickness = cap.Thickness, MoveX = cap.MoveX, MoveZ = cap.MoveZ, HoleDiameter = cap.Holes?.Diameter, HolesAcross = cap.Holes?.Across, HolesDeep = cap.Holes?.Deep,
            HoleSpacingX = cap.Holes?.SpacingX, HoleSpacingZ = cap.Holes?.SpacingZ, BeamSectionId = cap.BeamSectionId, BeamRunsDeep = cap.BeamRunsDeep,
        };

        internal SteelColumnCap ToDomain(string where) => new SteelColumnCap
        {
            Width = SteelColumnDocument.Needed(Width, where + nameof(Width)),
            Depth = SteelColumnDocument.Needed(Depth, where + nameof(Depth)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            MoveX = SteelColumnDocument.Needed(MoveX, where + nameof(MoveX)),
            MoveZ = SteelColumnDocument.Needed(MoveZ, where + nameof(MoveZ)),
            Holes = (HoleDiameter ?? HolesAcross ?? HolesDeep ?? HoleSpacingX ?? HoleSpacingZ) == null ? null : new SteelColumnCapHoles(SteelColumnDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
                SteelColumnDocument.Needed(HolesAcross, where + nameof(HolesAcross)), SteelColumnDocument.Needed(HolesDeep, where + nameof(HolesDeep)),
                SteelColumnDocument.Needed(HoleSpacingX, where + nameof(HoleSpacingX)), SteelColumnDocument.Needed(HoleSpacingZ, where + nameof(HoleSpacingZ))),
            BeamSectionId = string.IsNullOrWhiteSpace(BeamSectionId) ? null : BeamSectionId.Trim(),
            BeamRunsDeep = SteelColumnDocument.Needed(BeamRunsDeep, where + nameof(BeamRunsDeep)),
        };
    }

    /// <summary>I-88: a beam that arrives, whole, and what receives it: the part of its kind is there and the others are absent.</summary>
    public sealed class SteelColumnArrivalDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnFace? Face { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnFrom? From { get; set; }

        public double? At { get; set; }

        public SteelBeamContentDocument Beam { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BeamTemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BeamTemplateName { get; set; }

        public bool? AtRightEnd { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnArrivalKind? Kind { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnSeatDocument Seat { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnTabDocument Tab { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnBracketDocument Bracket { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnFlangePlatesDocument FlangePlates { get; set; }

        internal static SteelColumnArrivalDocument FromDomain(SteelColumnArrival one) => new SteelColumnArrivalDocument
        {
            Face = one.Face, From = one.From, At = one.At, Beam = SteelBeamContentDocument.FromDomain(one.Beam), BeamTemplateId = one.BeamTemplateId, BeamTemplateName = one.BeamTemplateName, AtRightEnd = one.AtRightEnd,
            Kind = one.Kind, Seat = SteelColumnSeatDocument.FromDomain(one.Seat), Tab = SteelColumnTabDocument.FromDomain(one.Tab), Bracket = SteelColumnBracketDocument.FromDomain(one.Bracket),
            FlangePlates = SteelColumnFlangePlatesDocument.FromDomain(one.FlangePlates),
        };

        internal SteelColumnArrival ToDomain(string where)
        {
            var kind = SteelColumnDocument.Known(Kind, where + nameof(Kind));
            if (kind == SteelColumnArrivalKind.Seat) SteelColumnDocument.Part(Seat, where + nameof(Seat));
            if (kind is SteelColumnArrivalKind.ShearTab or SteelColumnArrivalKind.FlangePlates) SteelColumnDocument.Part(Tab, where + nameof(Tab));
            if (kind == SteelColumnArrivalKind.FlangePlates) SteelColumnDocument.Part(FlangePlates, where + nameof(FlangePlates));
            if (kind == SteelColumnArrivalKind.Bracket) SteelColumnDocument.Part(Bracket, where + nameof(Bracket));
            return new SteelColumnArrival
            {
                Face = SteelColumnDocument.Known(Face, where + nameof(Face)),
                From = SteelColumnDocument.Known(From, where + nameof(From)),
                At = SteelColumnDocument.Needed(At, where + nameof(At)),
                Beam = SteelColumnDocument.Part(Beam, where + nameof(Beam)).ToDomain(where + nameof(Beam) + "."),
                BeamTemplateId = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateId.Trim(),
                BeamTemplateName = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateName,
                AtRightEnd = SteelColumnDocument.Needed(AtRightEnd, where + nameof(AtRightEnd)),
                Kind = kind,
                Seat = Seat?.ToDomain(where + nameof(Seat) + "."),
                Tab = Tab?.ToDomain(where + nameof(Tab) + "."),
                Bracket = Bracket?.ToDomain(where + nameof(Bracket) + "."),
                FlangePlates = FlangePlates?.ToDomain(where + nameof(FlangePlates) + "."),
            };
        }
    }

    /// <summary>I-88: a seat; <c>StiffenerThickness</c> is absent without a plate under it.</summary>
    public sealed class SteelColumnSeatDocument
    {
        public string SectionId { get; set; }

        public bool? LongLegUp { get; set; }

        public double? Length { get; set; }

        public bool? IsBolted { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? StiffenerThickness { get; set; }

        public bool? HasTopAngle { get; set; }

        public double? HoleDiameter { get; set; }

        public double? Gage { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelColumnSeatDocument FromDomain(SteelColumnSeat one) => one == null ? null : new SteelColumnSeatDocument
        {
            SectionId = one.SectionId, LongLegUp = one.LongLegUp, Length = one.Length, IsBolted = one.IsBolted, StiffenerThickness = one.StiffenerThickness, HasTopAngle = one.HasTopAngle,
            HoleDiameter = one.HoleDiameter, Gage = one.Gage, FromColumn = one.FromColumn,
        };

        internal SteelColumnSeat ToDomain(string where) => new SteelColumnSeat
        {
            SectionId = SteelColumnDocument.Id(SectionId, where + nameof(SectionId)),
            LongLegUp = SteelColumnDocument.Needed(LongLegUp, where + nameof(LongLegUp)),
            Length = SteelColumnDocument.Needed(Length, where + nameof(Length)),
            IsBolted = SteelColumnDocument.Needed(IsBolted, where + nameof(IsBolted)),
            StiffenerThickness = StiffenerThickness,
            HasTopAngle = SteelColumnDocument.Needed(HasTopAngle, where + nameof(HasTopAngle)),
            HoleDiameter = SteelColumnDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Gage = SteelColumnDocument.Needed(Gage, where + nameof(Gage)),
            FromColumn = SteelColumnDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: the plate bolted to the web of a beam; <c>Top</c> is absent when it is centred.</summary>
    public sealed class SteelColumnTabDocument
    {
        public double? Width { get; set; }

        public double? Height { get; set; }

        public double? Thickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Top { get; set; }

        public double? HoleDiameter { get; set; }

        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? FirstRow { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelColumnTabDocument FromDomain(SteelColumnTab one) => one == null ? null : new SteelColumnTabDocument
        {
            Width = one.Width, Height = one.Height, Thickness = one.Thickness, Top = one.Top, HoleDiameter = one.HoleDiameter, Rows = one.Rows, Pitch = one.Pitch, FirstRow = one.FirstRow, FromColumn = one.FromColumn,
        };

        internal SteelColumnTab ToDomain(string where) => new SteelColumnTab
        {
            Width = SteelColumnDocument.Needed(Width, where + nameof(Width)),
            Height = SteelColumnDocument.Needed(Height, where + nameof(Height)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            Top = Top,
            HoleDiameter = SteelColumnDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Rows = SteelColumnDocument.Needed(Rows, where + nameof(Rows)),
            Pitch = SteelColumnDocument.Needed(Pitch, where + nameof(Pitch)),
            FirstRow = SteelColumnDocument.Needed(FirstRow, where + nameof(FirstRow)),
            FromColumn = SteelColumnDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: the plates of the flanges of a beam.</summary>
    public sealed class SteelColumnFlangePlatesDocument
    {
        public double? Width { get; set; }

        public double? Reach { get; set; }

        public double? Thickness { get; set; }

        public double? Shim { get; set; }

        public double? HoleDiameter { get; set; }

        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? Gage { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelColumnFlangePlatesDocument FromDomain(SteelColumnFlangePlates one) => one == null ? null : new SteelColumnFlangePlatesDocument
        {
            Width = one.Width, Reach = one.Reach, Thickness = one.Thickness, Shim = one.Shim, HoleDiameter = one.HoleDiameter, Rows = one.Rows, Pitch = one.Pitch, Gage = one.Gage, FromColumn = one.FromColumn,
        };

        internal SteelColumnFlangePlates ToDomain(string where) => new SteelColumnFlangePlates
        {
            Width = SteelColumnDocument.Needed(Width, where + nameof(Width)),
            Reach = SteelColumnDocument.Needed(Reach, where + nameof(Reach)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            Shim = SteelColumnDocument.Needed(Shim, where + nameof(Shim)),
            HoleDiameter = SteelColumnDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Rows = SteelColumnDocument.Needed(Rows, where + nameof(Rows)),
            Pitch = SteelColumnDocument.Needed(Pitch, where + nameof(Pitch)),
            Gage = SteelColumnDocument.Needed(Gage, where + nameof(Gage)),
            FromColumn = SteelColumnDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: a bracket.</summary>
    public sealed class SteelColumnBracketDocument
    {
        public double? Width { get; set; }

        public double? Reach { get; set; }

        public double? Thickness { get; set; }

        public int? Ribs { get; set; }

        public double? RibSpacing { get; set; }

        public double? RibHeight { get; set; }

        public double? RibThickness { get; set; }

        /// <summary>Written only by the ones that have it.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? HasTopAngle { get; set; }

        public double? HoleDiameter { get; set; }

        public double? Gage { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelColumnBracketDocument FromDomain(SteelColumnBracket one) => one == null ? null : new SteelColumnBracketDocument
        {
            Width = one.Width, Reach = one.Reach, Thickness = one.Thickness, Ribs = one.Ribs, RibSpacing = one.RibSpacing, RibHeight = one.RibHeight, RibThickness = one.RibThickness, HasTopAngle = one.HasTopAngle ? true : null,
            HoleDiameter = one.HoleDiameter, Gage = one.Gage, FromColumn = one.FromColumn,
        };

        internal SteelColumnBracket ToDomain(string where) => new SteelColumnBracket
        {
            Width = SteelColumnDocument.Needed(Width, where + nameof(Width)),
            Reach = SteelColumnDocument.Needed(Reach, where + nameof(Reach)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            Ribs = SteelColumnDocument.Needed(Ribs, where + nameof(Ribs)),
            RibSpacing = SteelColumnDocument.Needed(RibSpacing, where + nameof(RibSpacing)),
            RibHeight = SteelColumnDocument.Needed(RibHeight, where + nameof(RibHeight)),
            RibThickness = SteelColumnDocument.Needed(RibThickness, where + nameof(RibThickness)),
            HasTopAngle = HasTopAngle ?? false,
            HoleDiameter = SteelColumnDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Gage = SteelColumnDocument.Needed(Gage, where + nameof(Gage)),
            FromColumn = SteelColumnDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: a group of stiffeners; <c>Arrival</c> is absent when they are at a height of their own.</summary>
    public sealed class SteelColumnStiffenerDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Arrival { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnFrom? From { get; set; }

        public double? At { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnStiffenerSides? Sides { get; set; }

        public double? Thickness { get; set; }

        public double? Clip { get; set; }

        internal static SteelColumnStiffenerDocument FromDomain(SteelColumnStiffener one) => new SteelColumnStiffenerDocument
        {
            Arrival = one.Arrival, From = one.From, At = one.At, Sides = one.Sides, Thickness = one.Thickness, Clip = one.Clip,
        };

        internal SteelColumnStiffener ToDomain(string where) => new SteelColumnStiffener
        {
            Arrival = Arrival,
            From = SteelColumnDocument.Known(From, where + nameof(From)),
            At = SteelColumnDocument.Needed(At, where + nameof(At)),
            Sides = SteelColumnDocument.Known(Sides, where + nameof(Sides)),
            Thickness = SteelColumnDocument.Needed(Thickness, where + nameof(Thickness)),
            Clip = SteelColumnDocument.Needed(Clip, where + nameof(Clip)),
        };
    }

    /// <summary>I-88: a group of holes; <c>SlotLength</c> is absent in a round one.</summary>
    public sealed class SteelColumnHoleGroupDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnPlace? Place { get; set; }

        public double? Diameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? SlotLength { get; set; }

        public int? Across { get; set; }

        public int? Rows { get; set; }

        public double? Gage { get; set; }

        public double? Pitch { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelColumnFrom? From { get; set; }

        public double? At { get; set; }

        public int? Count { get; set; }

        public double? Every { get; set; }

        internal static SteelColumnHoleGroupDocument FromDomain(SteelColumnHoleGroup one) => new SteelColumnHoleGroupDocument
        {
            Place = one.Place, Diameter = one.Diameter, SlotLength = one.SlotLength, Across = one.Across, Rows = one.Rows, Gage = one.Gage, Pitch = one.Pitch, From = one.From, At = one.At, Count = one.Count, Every = one.Every,
        };

        internal SteelColumnHoleGroup ToDomain(string where) => new SteelColumnHoleGroup
        {
            Place = SteelColumnDocument.Known(Place, where + nameof(Place)),
            Diameter = SteelColumnDocument.Needed(Diameter, where + nameof(Diameter)),
            SlotLength = SlotLength,
            Across = SteelColumnDocument.Needed(Across, where + nameof(Across)),
            Rows = SteelColumnDocument.Needed(Rows, where + nameof(Rows)),
            Gage = SteelColumnDocument.Needed(Gage, where + nameof(Gage)),
            Pitch = SteelColumnDocument.Needed(Pitch, where + nameof(Pitch)),
            From = SteelColumnDocument.Known(From, where + nameof(From)),
            At = SteelColumnDocument.Needed(At, where + nameof(At)),
            Count = SteelColumnDocument.Needed(Count, where + nameof(Count)),
            Every = SteelColumnDocument.Needed(Every, where + nameof(Every)),
        };
    }

    /// <summary>I-88 (ADR-0086): a template of columns in the register of the drawing (<see cref="DrawingTemplatesDocument.Columnas"/>).</summary>
    public sealed class SteelColumnTemplateDocument
    {
        public string SchemaVersion { get; set; }

        public string Id { get; set; }

        public string Name { get; set; }

        public SteelColumnContentDocument Content { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        internal static SteelColumnTemplateDocument FromDomain(SteelColumnTemplate template, SteelColumnTemplateDocument source) => new SteelColumnTemplateDocument
        {
            SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, SteelColumnDocument.CurrentSchemaVersion),
            ExtensionData = source?.ExtensionData,
            Id = template.Id,
            Name = template.Name,
            Content = SteelColumnContentDocument.FromDomain(template.Content),
        };

        internal SteelColumnTemplate ToDomain()
        {
            SchemaGuard.CheckReadable(SchemaVersion, SteelColumnDocument.CurrentSchemaVersion, "La plantilla de columna");
            return new SteelColumnTemplate(SteelColumnDocument.Id(Id, nameof(Id)), SteelColumnDocument.Id(Name, nameof(Name)), SteelColumnDocument.Part(Content, nameof(Content)).ToDomain(nameof(Content) + "."));
        }
    }
}
