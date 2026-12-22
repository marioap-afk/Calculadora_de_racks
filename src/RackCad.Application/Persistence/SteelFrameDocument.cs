using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-88 (ADR-0087): the versioned persistence DTO of a rigid FRAME, in the slot <c>SteelFrame</c> of the design wrapper. It keeps the INTENTION: what the user gave of the span and of
    /// the height, the two columns, the beam and the joints. The length of the beam, the heights of the columns, the holes both share, the views and the BOM are computed from it and
    /// never stored; a measure of a joint that is the one RackCad proposes is not written either.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN, as <see cref="SteelColumnDocument"/>: nullable, and unreadable when a required field is missing.
    /// The columns and the beam are the documents of the loose ones, which are frozen too. A guard test fills every property and reads it back.</para>
    /// </summary>
    public sealed class SteelFrameDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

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

        /// <summary>The frame this document describes; a required field missing throws <see cref="InvalidOperationException"/>.</summary>
        public SteelFrame ToDomain() => new SteelFrame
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

        internal static SteelFrameContentDocument FromDomain(SteelFrameContent one) => one == null ? null : new SteelFrameContentDocument
        {
            Left = SteelFrameSideDocument.FromDomain(one.Left), Right = SteelFrameSideDocument.FromDomain(one.Right), Beam = SteelBeamContentDocument.FromDomain(one.Beam),
            BeamTemplateId = one.BeamTemplateId, BeamTemplateName = one.BeamTemplateName,
        };

        internal SteelFrameContent ToDomain(string where) => new SteelFrameContent
        {
            Left = SteelFrameDocument.Part(Left, where + nameof(Left)).ToDomain(where + nameof(Left) + "."),
            Right = SteelFrameDocument.Part(Right, where + nameof(Right)).ToDomain(where + nameof(Right) + "."),
            Beam = SteelFrameDocument.Part(Beam, where + nameof(Beam)).ToDomain(where + nameof(Beam) + "."),
            BeamTemplateId = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateId.Trim(),
            BeamTemplateName = string.IsNullOrWhiteSpace(BeamTemplateId) ? null : BeamTemplateName,
        };
    }

    /// <summary>I-88: a side of a frame; <c>Base</c> is absent when it is the one of its column, and <c>Above</c> when the column ends at the beam.</summary>
    public sealed class SteelFrameSideDocument
    {
        public SteelColumnContentDocument Column { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ColumnTemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ColumnTemplateName { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Above { get; set; }

        public double? CapThickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameBaseDocument Base { get; set; }

        public SteelFrameJointDocument Joint { get; set; }

        internal static SteelFrameSideDocument FromDomain(SteelFrameSide one) => one == null ? null : new SteelFrameSideDocument
        {
            Column = SteelColumnContentDocument.FromDomain(one.Column), ColumnTemplateId = one.ColumnTemplateId, ColumnTemplateName = one.ColumnTemplateName, Above = one.Top.Above,
            CapThickness = one.Top.CapThickness, Base = SteelFrameBaseDocument.FromDomain(one.Base), Joint = SteelFrameJointDocument.FromDomain(one.Joint),
        };

        internal SteelFrameSide ToDomain(string where) => new SteelFrameSide
        {
            Column = SteelFrameDocument.Part(Column, where + nameof(Column)).ToDomain(where + nameof(Column) + "."),
            ColumnTemplateId = string.IsNullOrWhiteSpace(ColumnTemplateId) ? null : ColumnTemplateId.Trim(),
            ColumnTemplateName = string.IsNullOrWhiteSpace(ColumnTemplateId) ? null : ColumnTemplateName,
            Top = new SteelFrameTop(Above, SteelFrameDocument.Needed(CapThickness, where + nameof(CapThickness))),
            Base = Base?.ToDomain(where + nameof(Base) + "."),
            Joint = SteelFrameDocument.Part(Joint, where + nameof(Joint)).ToDomain(where + nameof(Joint) + "."),
        };
    }

    /// <summary>I-88: a base only of the frame.</summary>
    public sealed class SteelFrameBaseDocument
    {
        public SteelColumnBasePlateDocument Plate { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnGussetDocument Gusset { get; set; }

        internal static SteelFrameBaseDocument FromDomain(SteelFrameBase one) => one == null ? null : new SteelFrameBaseDocument
        {
            Plate = SteelColumnBasePlateDocument.FromDomain(one.Plate), Gusset = one.Gusset == null ? null : SteelColumnGussetDocument.FromDomain(one.Gusset),
        };

        internal SteelFrameBase ToDomain(string where) => new SteelFrameBase(SteelFrameDocument.Part(Plate, where + nameof(Plate)).ToDomain(where + nameof(Plate) + "."), Gusset?.ToDomain(where + nameof(Gusset) + "."));
    }

    /// <summary>I-88: a joint: the parts of its kind are there and the others are absent; <c>StiffenerThickness</c> is absent without stiffeners. In its parts, a measure that is absent is the one RackCad proposes.</summary>
    public sealed class SteelFrameJointDocument
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelFrameJointKind? Kind { get; set; }

        public double? Gap { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? StiffenerThickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameEndPlateDocument EndPlate { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameFlangePlatesDocument FlangePlates { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameTabDocument Tab { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameSeatDocument Seat { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameBracketDocument Bracket { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameWebAnglesDocument Angles { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameOverDocument Over { get; set; }

        internal static SteelFrameJointDocument FromDomain(SteelFrameJoint one) => one == null ? null : new SteelFrameJointDocument
        {
            Kind = one.Kind, Gap = one.Gap, StiffenerThickness = one.StiffenerThickness, EndPlate = SteelFrameEndPlateDocument.FromDomain(one.EndPlate),
            FlangePlates = SteelFrameFlangePlatesDocument.FromDomain(one.FlangePlates), Tab = SteelFrameTabDocument.FromDomain(one.Tab), Seat = SteelFrameSeatDocument.FromDomain(one.Seat),
            Bracket = SteelFrameBracketDocument.FromDomain(one.Bracket), Angles = SteelFrameWebAnglesDocument.FromDomain(one.Angles), Over = SteelFrameOverDocument.FromDomain(one.Over),
        };

        internal SteelFrameJoint ToDomain(string where)
        {
            var kind = SteelFrameDocument.Known(Kind, where + nameof(Kind));
            // The part of its kind is there: without it, it is not a joint.
            if (kind is SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate) SteelFrameDocument.Part(EndPlate, where + nameof(EndPlate));
            if (kind == SteelFrameJointKind.HaunchPlate) SteelFrameDocument.Part(EndPlate.Haunch, where + nameof(EndPlate) + "." + nameof(EndPlate.Haunch));
            if (kind == SteelFrameJointKind.FlangePlates) SteelFrameDocument.Part(FlangePlates, where + nameof(FlangePlates));
            if (kind is SteelFrameJointKind.FlangePlates or SteelFrameJointKind.ShearTab) SteelFrameDocument.Part(Tab, where + nameof(Tab));
            if (kind == SteelFrameJointKind.Seat) SteelFrameDocument.Part(Seat, where + nameof(Seat));
            if (kind == SteelFrameJointKind.Bracket) SteelFrameDocument.Part(Bracket, where + nameof(Bracket));
            if (kind == SteelFrameJointKind.WebAngles) SteelFrameDocument.Part(Angles, where + nameof(Angles));
            if (kind is SteelFrameJointKind.OverPlates or SteelFrameJointKind.OverFlange) SteelFrameDocument.Part(Over, where + nameof(Over));
            if (kind == SteelFrameJointKind.OverPlates) SteelFrameDocument.Part(Over.Bearing, where + nameof(Over) + "." + nameof(Over.Bearing));
            return new SteelFrameJoint
            {
                Kind = kind,
                Gap = SteelFrameDocument.Needed(Gap, where + nameof(Gap)),
                StiffenerThickness = StiffenerThickness,
                EndPlate = EndPlate?.ToDomain(where + nameof(EndPlate) + "."),
                FlangePlates = FlangePlates?.ToDomain(where + nameof(FlangePlates) + "."),
                Tab = Tab?.ToDomain(where + nameof(Tab) + "."),
                Seat = Seat?.ToDomain(where + nameof(Seat) + "."),
                Bracket = Bracket?.ToDomain(where + nameof(Bracket) + "."),
                Angles = Angles?.ToDomain(where + nameof(Angles) + "."),
                Over = Over?.ToDomain(where + nameof(Over) + "."),
            };
        }
    }

    /// <summary>I-88: a plate at the end of the beam.</summary>
    public sealed class SteelFrameEndPlateDocument
    {
        public double? Above { get; set; }

        public double? Below { get; set; }

        public double? Thickness { get; set; }

        public double? HoleDiameter { get; set; }

        public double? Gage { get; set; }

        public double? Pitch { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameHaunchDocument Haunch { get; set; }

        internal static SteelFrameEndPlateDocument FromDomain(SteelFrameEndPlate one) => one == null ? null : new SteelFrameEndPlateDocument
        {
            Above = one.Above, Below = one.Below, Thickness = one.Thickness, HoleDiameter = one.HoleDiameter, Gage = one.Gage, Pitch = one.Pitch, Haunch = SteelFrameHaunchDocument.FromDomain(one.Haunch),
        };

        internal SteelFrameEndPlate ToDomain(string where) => new SteelFrameEndPlate
        {
            Above = SteelFrameDocument.Needed(Above, where + nameof(Above)),
            Below = SteelFrameDocument.Needed(Below, where + nameof(Below)),
            Thickness = SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)),
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Gage = SteelFrameDocument.Needed(Gage, where + nameof(Gage)),
            Pitch = SteelFrameDocument.Needed(Pitch, where + nameof(Pitch)),
            Haunch = Haunch?.ToDomain(where + nameof(Haunch) + "."),
        };
    }

    /// <summary>I-88: the gusset under the beam.</summary>
    public sealed class SteelFrameHaunchDocument
    {
        public double? Along { get; set; }

        public double? Tall { get; set; }

        public double? Thickness { get; set; }

        public double? PlateThickness { get; set; }

        internal static SteelFrameHaunchDocument FromDomain(SteelFrameHaunch one) => one == null ? null : new SteelFrameHaunchDocument
        {
            Along = one.Along, Tall = one.Tall, Thickness = one.Thickness, PlateThickness = one.PlateThickness,
        };

        internal SteelFrameHaunch ToDomain(string where) => new SteelFrameHaunch(SteelFrameDocument.Needed(Along, where + nameof(Along)), SteelFrameDocument.Needed(Tall, where + nameof(Tall)), SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)), SteelFrameDocument.Needed(PlateThickness, where + nameof(PlateThickness)));
    }

    /// <summary>I-88: the plates of the flanges of the beam.</summary>
    public sealed class SteelFrameFlangePlatesDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Width { get; set; }

        public double? Thickness { get; set; }

        public double? Shim { get; set; }

        public double? HoleDiameter { get; set; }

        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? FromColumn { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Gage { get; set; }

        internal static SteelFrameFlangePlatesDocument FromDomain(SteelFrameFlangePlates one) => one == null ? null : new SteelFrameFlangePlatesDocument
        {
            Width = one.Width, Thickness = one.Thickness, Shim = one.Shim, HoleDiameter = one.HoleDiameter, Rows = one.Rows, Pitch = one.Pitch, FromColumn = one.FromColumn, Gage = one.Gage,
        };

        internal SteelFrameFlangePlates ToDomain(string where) => new SteelFrameFlangePlates
        {
            Width = Width,
            Thickness = SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)),
            Shim = SteelFrameDocument.Needed(Shim, where + nameof(Shim)),
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Rows = SteelFrameDocument.Needed(Rows, where + nameof(Rows)),
            Pitch = SteelFrameDocument.Needed(Pitch, where + nameof(Pitch)),
            FromColumn = SteelFrameDocument.Needed(FromColumn, where + nameof(FromColumn)),
            Gage = Gage,
        };
    }

    /// <summary>I-88: the plate of the web of the beam; <c>Top</c> is absent when it is centred.</summary>
    public sealed class SteelFrameTabDocument
    {
        public double? Width { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Height { get; set; }

        public double? Thickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Top { get; set; }

        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? FirstRow { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelFrameTabDocument FromDomain(SteelFrameTab one) => one == null ? null : new SteelFrameTabDocument
        {
            Width = one.Width, Height = one.Height, Thickness = one.Thickness, Top = one.Top, HoleDiameter = one.HoleDiameter, Rows = one.Rows, Pitch = one.Pitch, FirstRow = one.FirstRow,
            FromColumn = one.FromColumn,
        };

        internal SteelFrameTab ToDomain(string where) => new SteelFrameTab
        {
            Width = SteelFrameDocument.Needed(Width, where + nameof(Width)),
            Height = Height,
            Thickness = SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)),
            Top = Top,
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Rows = Rows,
            Pitch = SteelFrameDocument.Needed(Pitch, where + nameof(Pitch)),
            FirstRow = SteelFrameDocument.Needed(FirstRow, where + nameof(FirstRow)),
            FromColumn = SteelFrameDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: a seat; <c>StiffenerThickness</c> is absent without a plate under it.</summary>
    public sealed class SteelFrameSeatDocument
    {
        public string SectionId { get; set; }

        public bool? LongLegUp { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Length { get; set; }

        public bool? IsBolted { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? StiffenerThickness { get; set; }

        public bool? HasTopAngle { get; set; }

        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Gage { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelFrameSeatDocument FromDomain(SteelFrameSeat one) => one == null ? null : new SteelFrameSeatDocument
        {
            SectionId = one.SectionId, LongLegUp = one.LongLegUp, Length = one.Length, IsBolted = one.IsBolted, StiffenerThickness = one.StiffenerThickness, HasTopAngle = one.HasTopAngle,
            HoleDiameter = one.HoleDiameter, Gage = one.Gage, FromColumn = one.FromColumn,
        };

        internal SteelFrameSeat ToDomain(string where) => new SteelFrameSeat
        {
            SectionId = SteelFrameDocument.Id(SectionId, where + nameof(SectionId)),
            LongLegUp = SteelFrameDocument.Needed(LongLegUp, where + nameof(LongLegUp)),
            Length = Length,
            IsBolted = SteelFrameDocument.Needed(IsBolted, where + nameof(IsBolted)),
            StiffenerThickness = StiffenerThickness,
            HasTopAngle = SteelFrameDocument.Needed(HasTopAngle, where + nameof(HasTopAngle)),
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Gage = Gage,
            FromColumn = SteelFrameDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: a bracket.</summary>
    public sealed class SteelFrameBracketDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Width { get; set; }

        public double? Reach { get; set; }

        public double? Thickness { get; set; }

        public int? Ribs { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? RibSpacing { get; set; }

        public double? RibHeight { get; set; }

        public double? RibThickness { get; set; }

        public bool? HasTopAngle { get; set; }

        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Gage { get; set; }

        public double? FromColumn { get; set; }

        internal static SteelFrameBracketDocument FromDomain(SteelFrameBracket one) => one == null ? null : new SteelFrameBracketDocument
        {
            Width = one.Width, Reach = one.Reach, Thickness = one.Thickness, Ribs = one.Ribs, RibSpacing = one.RibSpacing, RibHeight = one.RibHeight, RibThickness = one.RibThickness,
            HasTopAngle = one.HasTopAngle, HoleDiameter = one.HoleDiameter, Gage = one.Gage, FromColumn = one.FromColumn,
        };

        internal SteelFrameBracket ToDomain(string where) => new SteelFrameBracket
        {
            Width = Width,
            Reach = SteelFrameDocument.Needed(Reach, where + nameof(Reach)),
            Thickness = SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)),
            Ribs = SteelFrameDocument.Needed(Ribs, where + nameof(Ribs)),
            RibSpacing = RibSpacing,
            RibHeight = SteelFrameDocument.Needed(RibHeight, where + nameof(RibHeight)),
            RibThickness = SteelFrameDocument.Needed(RibThickness, where + nameof(RibThickness)),
            HasTopAngle = SteelFrameDocument.Needed(HasTopAngle, where + nameof(HasTopAngle)),
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Gage = Gage,
            FromColumn = SteelFrameDocument.Needed(FromColumn, where + nameof(FromColumn)),
        };
    }

    /// <summary>I-88: the angles of the web of the beam.</summary>
    public sealed class SteelFrameWebAnglesDocument
    {
        public string SectionId { get; set; }

        public bool? LongLegOnWeb { get; set; }

        public bool? AtBothSides { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Height { get; set; }

        public bool? IsBolted { get; set; }

        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Rows { get; set; }

        public double? Pitch { get; set; }

        public double? FirstRow { get; set; }

        public double? WebGage { get; set; }

        public double? OtherGage { get; set; }

        internal static SteelFrameWebAnglesDocument FromDomain(SteelFrameWebAngles one) => one == null ? null : new SteelFrameWebAnglesDocument
        {
            SectionId = one.SectionId, LongLegOnWeb = one.LongLegOnWeb, AtBothSides = one.AtBothSides, Height = one.Height, IsBolted = one.IsBolted, HoleDiameter = one.HoleDiameter, Rows = one.Rows,
            Pitch = one.Pitch, FirstRow = one.FirstRow, WebGage = one.WebGage, OtherGage = one.OtherGage,
        };

        internal SteelFrameWebAngles ToDomain(string where) => new SteelFrameWebAngles
        {
            SectionId = SteelFrameDocument.Id(SectionId, where + nameof(SectionId)),
            LongLegOnWeb = SteelFrameDocument.Needed(LongLegOnWeb, where + nameof(LongLegOnWeb)),
            AtBothSides = SteelFrameDocument.Needed(AtBothSides, where + nameof(AtBothSides)),
            Height = Height,
            IsBolted = SteelFrameDocument.Needed(IsBolted, where + nameof(IsBolted)),
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Rows = Rows,
            Pitch = SteelFrameDocument.Needed(Pitch, where + nameof(Pitch)),
            FirstRow = SteelFrameDocument.Needed(FirstRow, where + nameof(FirstRow)),
            WebGage = SteelFrameDocument.Needed(WebGage, where + nameof(WebGage)),
            OtherGage = SteelFrameDocument.Needed(OtherGage, where + nameof(OtherGage)),
        };
    }

    /// <summary>I-88: a beam that goes over the column; <c>CapGusset</c> is absent without gussets under the cap.</summary>
    public sealed class SteelFrameOverDocument
    {
        public double? Overhang { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? CapAlong { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? CapAcross { get; set; }

        public double? CapThickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SteelFrameBolts? Bolts { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? InnerSpacing { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? OuterSpacing { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Gage { get; set; }

        public double? HoleDiameter { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameBearingPlateDocument Bearing { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameCapGussetDocument CapGusset { get; set; }

        internal static SteelFrameOverDocument FromDomain(SteelFrameOver one) => one == null ? null : new SteelFrameOverDocument
        {
            Overhang = one.Overhang, CapAlong = one.CapAlong, CapAcross = one.CapAcross, CapThickness = one.CapThickness, Bolts = one.Bolts, InnerSpacing = one.InnerSpacing,
            OuterSpacing = one.OuterSpacing, Gage = one.Gage, HoleDiameter = one.HoleDiameter, Bearing = SteelFrameBearingPlateDocument.FromDomain(one.Bearing),
            CapGusset = SteelFrameCapGussetDocument.FromDomain(one.CapGusset),
        };

        internal SteelFrameOver ToDomain(string where) => new SteelFrameOver
        {
            Overhang = SteelFrameDocument.Needed(Overhang, where + nameof(Overhang)),
            CapAlong = CapAlong,
            CapAcross = CapAcross,
            CapThickness = SteelFrameDocument.Needed(CapThickness, where + nameof(CapThickness)),
            Bolts = Bolts == null ? null : SteelFrameDocument.Known(Bolts, where + nameof(Bolts)),
            InnerSpacing = InnerSpacing,
            OuterSpacing = OuterSpacing,
            Gage = Gage,
            HoleDiameter = SteelFrameDocument.Needed(HoleDiameter, where + nameof(HoleDiameter)),
            Bearing = Bearing?.ToDomain(where + nameof(Bearing) + "."),
            CapGusset = CapGusset?.ToDomain(where + nameof(CapGusset) + "."),
        };
    }

    /// <summary>I-88: the plate under a beam that goes over the column; without its measures it is as large as the cap.</summary>
    public sealed class SteelFrameBearingPlateDocument
    {
        public double? Thickness { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Along { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Across { get; set; }

        internal static SteelFrameBearingPlateDocument FromDomain(SteelFrameBearingPlate one) => one == null ? null : new SteelFrameBearingPlateDocument
        {
            Thickness = one.Thickness, Along = one.Along, Across = one.Across,
        };

        internal SteelFrameBearingPlate ToDomain(string where) => new SteelFrameBearingPlate(SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)), Along, Across);
    }

    /// <summary>I-88: the gussets under a cap.</summary>
    public sealed class SteelFrameCapGussetDocument
    {
        public double? Tall { get; set; }

        public double? Thickness { get; set; }

        internal static SteelFrameCapGussetDocument FromDomain(SteelFrameCapGusset one) => one == null ? null : new SteelFrameCapGussetDocument
        {
            Tall = one.Tall, Thickness = one.Thickness,
        };

        internal SteelFrameCapGusset ToDomain(string where) => new SteelFrameCapGusset(SteelFrameDocument.Needed(Tall, where + nameof(Tall)), SteelFrameDocument.Needed(Thickness, where + nameof(Thickness)));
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
