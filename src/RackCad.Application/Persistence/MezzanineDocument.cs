using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the versioned persistence DTO of a modular MEZZANINE, in the slot <c>Mezzanine</c> of the design wrapper. It keeps
    /// the INTENTION, what the page describes; the largueros the rule gives, the heights, the views and the BOM are computed from it and never stored.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN: a rename orphans every mezzanine saved. A guard test fills every
    /// property with a value of its own and reads it back, so a field added and forgotten here fails the build.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A required field missing makes the document unreadable (<see cref="ToDomain"/> throws), never a
    /// mezzanine of zeros; only the name, the source of a type of front and the recipe of a cabecera may be missing. The unknown fields of the
    /// mezzanine itself survive a load and save; the ones deeper inside do not, as in the other racks (I-11 is not recursive): a later version that
    /// adds one there has to raise the MAJOR, and <see cref="SchemaGuard"/> refuses a higher one. 2.0 added the railing with rails (the marks of the aisles and
    /// the stairs that give to one); a 1.0 reads as it was drawn, with the posts alone. 3.0 says what there is at each end of an aisle, floor by floor, where 2.0 had
    /// one mark for all of them. 4.0 has the railing floor by floor, with the ground, and the cargadores by distance: before it every floor had the same rails,
    /// the ground none, and the cargadores were so many per front, four inside the racks. 5.0 says what there is at the face of a front in place of the railing; before it,
    /// the railing went on all of them. I-91 added the dimensions without a new version: a build before it keeps them as unknown fields and draws Estándar.</para>
    /// </summary>
    public sealed class MezzanineDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "5.0";

        public string SchemaVersion { get; set; }

        public string Name { get; set; }

        public double? BeamLength { get; set; }

        /// <summary>One per cell; null where the cell has the length of the mezzanine.</summary>
        public List<double?> CellLengths { get; set; }

        public double? Depth { get; set; }

        public double? PostPeralte { get; set; }

        public List<MezzanineFloorDocument> Floors { get; set; }

        public List<MezzanineFrontTypeDocument> Types { get; set; }

        public List<MezzanineFrameDocument> Frames { get; set; }

        public List<MezzanineFrameDocument> Posts { get; set; }

        public List<MezzanineLineDocument> Lines { get; set; }

        public int? LastLineId { get; set; }

        public List<MezzanineAisleDocument> Aisles { get; set; }

        public List<MezzanineBeamOverrideDocument> Overrides { get; set; }

        /// <summary>What there is at the faces of some fronts in place of the railing.</summary>
        public List<MezzanineOpeningDocument> Openings { get; set; }

        public double? RailingRise { get; set; }

        public bool? RailingLongFaces { get; set; }

        public bool? RailingEnds { get; set; }

        /// <summary>Absent in a mezzanine saved before its railing had rails: it goes on with its posts only. With it, the fields of the rails are required.</summary>
        public MezzanineRailingKind? RailingKind { get; set; }

        /// <summary>Only read, before 4.0: the rails of every floor. <see cref="RailingLevels"/> says them now.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? RailingRails { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? RailingTop { get; set; }

        /// <summary>What the railing has over the ground and over each floor, from the ground up.</summary>
        public List<MezzanineRailLevelDocument> RailingLevels { get; set; }

        public MezzanineSeparator? RailingSeparator { get; set; }

        public MezzanineBeam? RailingBeam { get; set; }

        public double? RailingBeamPeralte { get; set; }

        public List<MezzanineAccessDocument> Accesses { get; set; }

        public double? GratingFront { get; set; }

        public int? GratingPerLevel { get; set; }

        public int? SeparatorsPerFrame { get; set; }

        /// <summary>The cargadores inside the racks.</summary>
        public int? InsideJoistsPerCell { get; set; }

        public bool? InsideJoistsByDistance { get; set; }

        public double? InsideJoistDistance { get; set; }

        public bool? Net { get; set; }

        /// <summary>I-91: the number of <see cref="DimensionDetail"/>, written only when it is not Estándar, so a mezzanine as before is saved as before. Absent is Estándar.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Dimensions { get; set; }

        /// <summary>I-91: the number of <see cref="DimensionViewVisibility"/> as it is, as in the other systems; absent is every family.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? DimensionViews { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a mezzanine; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static MezzanineDocument FromDomain(MezzanineRack rack, MezzanineDocument source = null)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            return new MezzanineDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = rack.Name,
                BeamLength = rack.BeamLength,
                CellLengths = rack.CellLengths.ToList(),
                Depth = rack.Depth,
                PostPeralte = rack.PostPeralte,
                Floors = rack.Floors.Select(floor => new MezzanineFloorDocument { Height = floor.Height, BeamPeralte = floor.BeamPeralte, Deck = floor.Deck }).ToList(),
                Types = rack.Types.Select(MezzanineFrontTypeDocument.FromDomain).ToList(),
                Frames = rack.Frames.Select(MezzanineFrameDocument.FromDomain).ToList(),
                Posts = rack.Posts.Select(MezzanineFrameDocument.FromDomain).ToList(),
                Lines = rack.Lines.Select(MezzanineLineDocument.FromDomain).ToList(),
                LastLineId = rack.LastLineId,
                Aisles = rack.Aisles.Select(MezzanineAisleDocument.FromDomain).ToList(),
                Overrides = rack.Overrides.Select(one => new MezzanineBeamOverrideDocument { Line = one.LineId, Cell = one.Cell, Floor = one.Floor, Face = one.Face, Beam = one.Beam }).ToList(),
                Openings = rack.Openings.Select(one => new MezzanineOpeningDocument { Line = one.LineId, Cell = one.Cell, Floor = one.Floor, Face = one.Face, End = one.End }).ToList(),
                RailingRise = rack.Railing.Rise,
                RailingLongFaces = rack.Railing.LongFaces,
                RailingEnds = rack.Railing.Ends,
                RailingKind = rack.Railing.Kind,
                RailingLevels = rack.Railing.Levels.Select(level => new MezzanineRailLevelDocument
                {
                    Separators = level.Separators, BeamsBy = level.BeamsBy, Beams = level.Beams, Top = level.Top, Clear = level.Clear,
                }).ToList(),
                RailingSeparator = rack.Railing.Separator,
                RailingBeam = rack.Railing.Beam,
                RailingBeamPeralte = rack.Railing.BeamPeralte,
                Accesses = rack.Accesses.Select(MezzanineAccessDocument.FromDomain).ToList(),
                GratingFront = rack.Grating.Front,
                GratingPerLevel = rack.Grating.PerLevel,
                SeparatorsPerFrame = rack.SeparatorsPerFrame,
                InsideJoistsPerCell = rack.InsideJoists.PerCell,
                InsideJoistsByDistance = rack.InsideJoists.ByDistance,
                InsideJoistDistance = rack.InsideJoists.Distance,
                Net = rack.Net,
                Dimensions = rack.Dimensions == DimensionDetail.Standard ? null : (int)rack.Dimensions,
                DimensionViews = (int?)rack.DimensionViews,
            };
        }

        /// <summary>The mezzanine this document describes; a required field missing throws <see cref="InvalidOperationException"/>.</summary>
        public MezzanineRack ToDomain() => new MezzanineRack
        {
            Name = Name ?? string.Empty,
            BeamLength = BeamLength ?? throw Missing(nameof(BeamLength)),
            CellLengths = CellLengths?.ToArray() ?? throw Missing(nameof(CellLengths)),
            Depth = Depth ?? throw Missing(nameof(Depth)),
            PostPeralte = PostPeralte ?? throw Missing(nameof(PostPeralte)),
            Floors = Each(Floors, nameof(Floors), (floor, where) => new MezzanineFloor(floor.Height ?? throw Missing(where + nameof(floor.Height)),
                floor.BeamPeralte ?? throw Missing(where + nameof(floor.BeamPeralte)), Known(floor.Deck, where + nameof(floor.Deck)))),
            Types = Each(Types, nameof(Types), (type, where) => type.ToDomain(where)),
            Frames = Each(Frames, nameof(Frames), (frame, where) => frame.ToDomain(where)),
            Posts = Each(Posts, nameof(Posts), (post, where) => post.ToDomain(where)),
            Lines = Each(Lines, nameof(Lines), (line, where) => line.ToDomain(where)),
            LastLineId = LastLineId ?? throw Missing(nameof(LastLineId)),
            Aisles = Each(Aisles, nameof(Aisles), (aisle, where) => aisle.ToDomain(where, CellLengths.Count, Major)),
            Overrides = Each(Overrides, nameof(Overrides), (one, where) => new MezzanineBeamOverride(one.Line ?? throw Missing(where + nameof(one.Line)),
                one.Cell ?? throw Missing(where + nameof(one.Cell)), one.Floor ?? throw Missing(where + nameof(one.Floor)),
                Known(one.Face, where + nameof(one.Face)), Known(one.Beam, where + nameof(one.Beam)))),
            Openings = Major < 5 ? Array.Empty<MezzanineOpening>() : Each(Openings, nameof(Openings), (one, where) => new MezzanineOpening(one.Line ?? throw Missing(where + nameof(one.Line)),
                one.Cell ?? throw Missing(where + nameof(one.Cell)), one.Floor ?? throw Missing(where + nameof(one.Floor)),
                Known(one.Face, where + nameof(one.Face)), Known(one.End, where + nameof(one.End)))),
            Railing = RailingToDomain(new MezzanineRailing(RailingRise ?? throw Missing(nameof(RailingRise)), RailingLongFaces ?? throw Missing(nameof(RailingLongFaces)),
                RailingEnds ?? throw Missing(nameof(RailingEnds)))),
            Accesses = Each(Accesses, nameof(Accesses), (access, where) => access.ToDomain(where)),
            Grating = new MezzanineGrating(GratingFront ?? throw Missing(nameof(GratingFront)), GratingPerLevel ?? throw Missing(nameof(GratingPerLevel))),
            SeparatorsPerFrame = SeparatorsPerFrame ?? throw Missing(nameof(SeparatorsPerFrame)),
            InsideJoists = Major < 4 ? MezzanineEditing.DefaultJoists : new MezzanineJoists(InsideJoistsByDistance ?? throw Missing(nameof(InsideJoistsByDistance)),
                InsideJoistsPerCell ?? throw Missing(nameof(InsideJoistsPerCell)), InsideJoistDistance ?? throw Missing(nameof(InsideJoistDistance))),
            Net = Net ?? throw Missing(nameof(Net)),
            Dimensions = Dimensions is { } detail ? Known((DimensionDetail?)detail, nameof(Dimensions)) : DimensionDetail.Standard,
            DimensionViews = (DimensionViewVisibility?)DimensionViews, // as the other systems: the number as it is, no mask
        };

        private int Major => SchemaVersionPolicy.MajorOf(SchemaVersion);

        private MezzanineRailing RailingToDomain(MezzanineRailing posts) => RailingKind == null && Major < 2 ? posts with { Levels = MezzanineRails.LevelsFor(Floors.Count) } : posts with
        {
            Kind = Known(RailingKind, nameof(RailingKind)),
            Levels = Major < 4 ? SameLevels(RailingRails ?? throw Missing(nameof(RailingRails)), RailingTop ?? throw Missing(nameof(RailingTop)))
                : Each(RailingLevels, nameof(RailingLevels), (level, where) => new MezzanineRailLevel(level.Separators ?? throw Missing(where + nameof(level.Separators)),
                    Known(level.BeamsBy, where + nameof(level.BeamsBy)), level.Beams ?? throw Missing(where + nameof(level.Beams)),
                    level.Top ?? throw Missing(where + nameof(level.Top)), level.Clear ?? throw Missing(where + nameof(level.Clear)))),
            Separator = Known(RailingSeparator, nameof(RailingSeparator)),
            Beam = Known(RailingBeam, nameof(RailingBeam)),
            BeamPeralte = RailingBeamPeralte ?? throw Missing(nameof(RailingBeamPeralte)),
        };

        // As it was before 4.0: the same rails over every floor, and none over the ground.
        private IReadOnlyList<MezzanineRailLevel> SameLevels(int rails, double top) =>
            Enumerable.Repeat(MezzanineRails.FloorLevel with { Separators = rails, Beams = rails, Top = top }, Floors.Count)
                .Prepend(MezzanineRails.GroundLevel with { BeamsBy = MezzanineRailBeams.None }).ToArray();

        internal static IReadOnlyList<TOut> Each<TIn, TOut>(IReadOnlyList<TIn> items, string name, Func<TIn, string, TOut> read) where TIn : class
        {
            if (items == null) throw Missing(name);
            var result = new TOut[items.Count];
            for (var i = 0; i < result.Length; i++) result[i] = read(items[i] ?? throw Missing(name + "[" + i + "]"), name + "[" + i + "].");
            return result;
        }

        internal static T Known<T>(T? value, string where) where T : struct, Enum
        {
            var known = value ?? throw Missing(where);
            if (!Enum.IsDefined(typeof(T), known))
                throw new InvalidOperationException("Los datos del mezzanine tienen en «" + where + "» un valor que esta versión no conoce: no se leen.");
            return known;
        }

        internal static InvalidOperationException Missing(string field) =>
            new InvalidOperationException("Los datos del mezzanine no tienen el campo «" + field + "»: no se leen.");
    }

    /// <summary>I-78 (Lote 5): a floor. Its names on disk are FROZEN, as those of every document of this file.</summary>
    public sealed class MezzanineFloorDocument
    {
        public double? Height { get; set; }

        public double? BeamPeralte { get; set; }

        public MezzanineDeck? Deck { get; set; }
    }

    /// <summary>I-78 (Lote 5): what the railing has over a floor or over the ground.</summary>
    public sealed class MezzanineRailLevelDocument
    {
        public int? Separators { get; set; }

        public MezzanineRailBeams? BeamsBy { get; set; }

        public int? Beams { get; set; }

        public double? Top { get; set; }

        public double? Clear { get; set; }
    }

    /// <summary>I-78 (Lote 5): a load level of a type of front.</summary>
    public sealed class MezzanineLevelDocument
    {
        public double? Separation { get; set; }

        public MezzanineBeam? Beam { get; set; }

        public double? BeamPeralte { get; set; }

        public MezzanineSurface? Surface { get; set; }
    }

    /// <summary>I-78 (Lote 5): a type of front; the fields <c>Source…</c> are absent when its levels are its own.</summary>
    public sealed class MezzanineFrontTypeDocument
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public int? Color { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public MezzanineSourceKind? SourceKind { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string SourceId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? SourceFront { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string SourceName { get; set; }

        /// <summary>The levels of the source as it had them, each at its height from the ground.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<MezzanineSourceLevelDocument> SourceLevels { get; set; }

        public List<List<MezzanineLevelDocument>> Sections { get; set; }

        public List<MezzanineInside> Inside { get; set; }

        internal static MezzanineFrontTypeDocument FromDomain(MezzanineFrontType type) => new MezzanineFrontTypeDocument
        {
            Id = type.Id,
            Name = type.Name,
            Code = type.Code,
            Color = type.Color,
            SourceKind = type.Source?.Kind,
            SourceId = type.Source?.Id,
            SourceFront = type.Source?.Front,
            SourceName = type.Source?.Name,
            SourceLevels = type.Source == null ? null
                : type.SourceLevels.Select(level => new MezzanineSourceLevelDocument { Y = level.Y, Beam = level.Beam, BeamPeralte = level.BeamPeralte, Surface = level.Surface }).ToList(),
            Sections = type.Sections.Select(section => section.Select(level => new MezzanineLevelDocument
            {
                Separation = level.Separation, Beam = level.Beam, BeamPeralte = level.BeamPeralte, Surface = level.Surface,
            }).ToList()).ToList(),
            Inside = type.Inside.ToList(),
        };

        internal MezzanineFrontType ToDomain(string where) => new MezzanineFrontType(Id ?? throw MezzanineDocument.Missing(where + nameof(Id)), Name ?? string.Empty,
            Code ?? string.Empty, Color ?? throw MezzanineDocument.Missing(where + nameof(Color)),
            SourceKind == null ? null : new MezzanineLevelSource(MezzanineDocument.Known(SourceKind, where + nameof(SourceKind)),
                SourceId ?? throw MezzanineDocument.Missing(where + nameof(SourceId)), SourceFront ?? throw MezzanineDocument.Missing(where + nameof(SourceFront)), SourceName ?? string.Empty),
            MezzanineDocument.Each(Sections, where + nameof(Sections), (section, at) => MezzanineDocument.Each(section, at.TrimEnd('.'), (level, place) => new MezzanineLevel(
                level.Separation ?? throw MezzanineDocument.Missing(place + nameof(level.Separation)), MezzanineDocument.Known(level.Beam, place + nameof(level.Beam)),
                level.BeamPeralte ?? throw MezzanineDocument.Missing(place + nameof(level.BeamPeralte)), MezzanineDocument.Known(level.Surface, place + nameof(level.Surface))))),
            Inside?.Select(one => MezzanineDocument.Known<MezzanineInside>(one, where + nameof(Inside))).ToArray() ?? throw MezzanineDocument.Missing(where + nameof(Inside)))
        {
            SourceLevels = SourceKind == null ? Array.Empty<MezzanineSourceLevel>() : MezzanineDocument.Each(SourceLevels, where + nameof(SourceLevels), (level, place) => new MezzanineSourceLevel(
                level.Y ?? throw MezzanineDocument.Missing(place + nameof(level.Y)), MezzanineDocument.Known(level.Beam, place + nameof(level.Beam)),
                level.BeamPeralte ?? throw MezzanineDocument.Missing(place + nameof(level.BeamPeralte)), MezzanineDocument.Known(level.Surface, place + nameof(level.Surface)))),
        };
    }

    /// <summary>I-78 (Lote 5): one larguero of the source of a type of front, at its height.</summary>
    public sealed class MezzanineSourceLevelDocument
    {
        public double? Y { get; set; }

        public MezzanineBeam? Beam { get; set; }

        public double? BeamPeralte { get; set; }

        public MezzanineSurface? Surface { get; set; }
    }

    /// <summary>I-78 (Lote 5): a cabecera or a single post; <see cref="Recipe"/> only when it was edited in its editor.</summary>
    public sealed class MezzanineFrameDocument
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string PostId { get; set; }

        public bool? AutoHeight { get; set; }

        public double? Height { get; set; }

        public double? Reinforcement { get; set; }

        public bool? WholeReinforcement { get; set; }

        public double? PanelClear { get; set; }

        public string PlateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RackFrameProjectDocument Recipe { get; set; }

        internal static MezzanineFrameDocument FromDomain(MezzanineFrame frame) => new MezzanineFrameDocument
        {
            Id = frame.Id,
            Name = frame.Name,
            PostId = frame.PostId,
            AutoHeight = frame.AutoHeight,
            Height = frame.Height,
            Reinforcement = frame.Reinforcement,
            WholeReinforcement = frame.WholeReinforcement,
            PanelClear = frame.PanelClear,
            PlateId = frame.PlateId,
            Recipe = frame.Recipe == null ? null : RackFrameProjectDocument.FromConfiguration(frame.Recipe),
        };

        internal MezzanineFrame ToDomain(string where) => new MezzanineFrame(Id ?? throw MezzanineDocument.Missing(where + nameof(Id)), Name ?? string.Empty, PostId,
            AutoHeight ?? throw MezzanineDocument.Missing(where + nameof(AutoHeight)), Height ?? throw MezzanineDocument.Missing(where + nameof(Height)),
            Reinforcement ?? throw MezzanineDocument.Missing(where + nameof(Reinforcement)), WholeReinforcement ?? throw MezzanineDocument.Missing(where + nameof(WholeReinforcement)),
            PanelClear ?? throw MezzanineDocument.Missing(where + nameof(PanelClear)), PlateId,
            // Its own document takes a null among its pieces for granted never to come.
            Recipe == null ? null : Recipe.Horizontals?.Contains(null) == true || Recipe.Panels?.Contains(null) == true ? throw MezzanineDocument.Missing(where + nameof(Recipe)) : Recipe.ToConfiguration());
    }

    /// <summary>I-78 (Lote 5): a line.</summary>
    public sealed class MezzanineLineDocument
    {
        public int? Id { get; set; }

        public string Name { get; set; }

        public MezzanineLineKind? Kind { get; set; }

        /// <summary>One per cell; null where the line has nothing.</summary>
        public List<string> Cells { get; set; }

        public string Frame { get; set; }

        public double? Depth { get; set; }

        public bool? RailLeft { get; set; }

        public bool? RailRight { get; set; }

        public List<int> OtherPosts { get; set; }

        public string OtherFrame { get; set; }

        internal static MezzanineLineDocument FromDomain(MezzanineLine line) => new MezzanineLineDocument
        {
            Id = line.Id,
            Name = line.Name,
            Kind = line.Kind,
            Cells = line.Cells.ToList(),
            Frame = line.FrameId,
            Depth = line.Depth,
            RailLeft = line.RailLeft,
            RailRight = line.RailRight,
            OtherPosts = line.OtherPosts.ToList(),
            OtherFrame = line.OtherFrameId,
        };

        internal MezzanineLine ToDomain(string where) => new MezzanineLine(Id ?? throw MezzanineDocument.Missing(where + nameof(Id)), Name ?? string.Empty,
            MezzanineDocument.Known(Kind, where + nameof(Kind)), Cells?.ToArray() ?? throw MezzanineDocument.Missing(where + nameof(Cells)),
            Frame ?? throw MezzanineDocument.Missing(where + nameof(Frame)), Depth ?? throw MezzanineDocument.Missing(where + nameof(Depth)),
            RailLeft ?? throw MezzanineDocument.Missing(where + nameof(RailLeft)), RailRight ?? throw MezzanineDocument.Missing(where + nameof(RailRight)),
            OtherPosts?.ToArray() ?? throw MezzanineDocument.Missing(where + nameof(OtherPosts)), OtherFrame);
    }

    /// <summary>I-78 (Lote 5): an aisle. <see cref="Floors"/> has one text per floor with a 1 or a 0 per cell: a mezzanine can have thousands of them.</summary>
    public sealed class MezzanineAisleDocument
    {
        public double? Width { get; set; }

        public MezzanineAisleUse? Use { get; set; }

        public MezzanineAisleSupport? Support { get; set; }

        public int? JoistsPerCell { get; set; }

        /// <summary>Absent before 4.0, where they were so many per front.</summary>
        public bool? JoistsByDistance { get; set; }

        public double? JoistDistance { get; set; }

        public List<string> Floors { get; set; }

        /// <summary>What there is at each end, one per floor. Absent before 3.0: <see cref="RailLeft"/> and <see cref="RailRight"/> say it.</summary>
        public List<MezzanineEnd> Left { get; set; }

        public List<MezzanineEnd> Right { get; set; }

        /// <summary>Only read, in a 2.0: whether the railing closed the end on every floor. A 1.0 has neither: it did.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? RailLeft { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? RailRight { get; set; }

        internal static MezzanineAisleDocument FromDomain(MezzanineAisle aisle) => new MezzanineAisleDocument
        {
            Width = aisle.Width,
            Use = aisle.Use,
            Support = aisle.Support,
            JoistsPerCell = aisle.Joists.PerCell,
            JoistsByDistance = aisle.Joists.ByDistance,
            JoistDistance = aisle.Joists.Distance,
            Floors = Enumerable.Range(0, aisle.Floors[0].Count).Select(floor => new string(aisle.Floors.Select(cell => cell[floor] ? '1' : '0').ToArray())).ToList(),
            Left = aisle.Left.ToList(),
            Right = aisle.Right.ToList(),
        };

        internal MezzanineAisle ToDomain(string where, int cells, int major)
        {
            var floors = MezzanineDocument.Each(Floors, where + nameof(Floors), (text, at) =>
                text.Length == cells && text.All(one => one == '0' || one == '1') ? text : throw MezzanineDocument.Missing(at.TrimEnd('.')));
            return new MezzanineAisle(Width ?? throw MezzanineDocument.Missing(where + nameof(Width)), MezzanineDocument.Known(Use, where + nameof(Use)),
                MezzanineDocument.Known(Support, where + nameof(Support)), new MezzanineJoists(JoistsByDistance ?? (major < 4 ? false : throw MezzanineDocument.Missing(where + nameof(JoistsByDistance))),
                    JoistsPerCell ?? throw MezzanineDocument.Missing(where + nameof(JoistsPerCell)), JoistDistance ?? (major < 4 ? MezzanineEditing.DefaultJoists.Distance : throw MezzanineDocument.Missing(where + nameof(JoistDistance)))),
                Enumerable.Range(0, cells).Select(cell => (IReadOnlyList<bool>)floors.Select(text => text[cell] == '1').ToArray()).ToArray())
            {
                Left = EndsOf(Left, RailLeft, nameof(Left)), Right = EndsOf(Right, RailRight, nameof(Right)),
            };

            IReadOnlyList<MezzanineEnd> EndsOf(List<MezzanineEnd> ends, bool? rail, string name) => ends?.Select(one => MezzanineDocument.Known<MezzanineEnd>(one, where + name)).ToArray()
                ?? (major >= 3 ? throw MezzanineDocument.Missing(where + name) : Enumerable.Repeat(rail == false ? MezzanineEnd.Other : MezzanineEnd.Railing, floors.Count).ToArray());
        }
    }

    /// <summary>I-78 (Lote 5): a larguero of a floor chosen by hand; <see cref="Line"/> is the id of its line.</summary>
    public sealed class MezzanineBeamOverrideDocument
    {
        public int? Line { get; set; }

        public int? Cell { get; set; }

        public int? Floor { get; set; }

        public MezzanineFace? Face { get; set; }

        public MezzanineBeam? Beam { get; set; }
    }

    /// <summary>I-78 (Lote 5): what there is at a face of a front in place of the railing; <see cref="Floor"/> is -1 at the ground.</summary>
    public sealed class MezzanineOpeningDocument
    {
        public int? Line { get; set; }

        public int? Cell { get; set; }

        public int? Floor { get; set; }

        public MezzanineFace? Face { get; set; }

        public MezzanineEnd? End { get; set; }
    }

    /// <summary>I-78 (Lote 5): a stair or a pallet gate.</summary>
    public sealed class MezzanineAccessDocument
    {
        public string Id { get; set; }

        public MezzanineAccessKind? Kind { get; set; }

        public string Name { get; set; }

        public MezzanineSide? Side { get; set; }

        public int? At { get; set; }

        public int? From { get; set; }

        public int? To { get; set; }

        public double? Width { get; set; }

        /// <summary>Absent in an access beside a line or a cell.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? InAisle { get; set; }

        internal static MezzanineAccessDocument FromDomain(MezzanineAccess access) => new MezzanineAccessDocument
        {
            Id = access.Id, Kind = access.Kind, Name = access.Name, Side = access.Side, At = access.At, From = access.From, To = access.To, Width = access.Width, InAisle = access.InAisle ? true : null,
        };

        internal MezzanineAccess ToDomain(string where) => new MezzanineAccess(Id ?? throw MezzanineDocument.Missing(where + nameof(Id)), MezzanineDocument.Known(Kind, where + nameof(Kind)),
            Name ?? string.Empty, MezzanineDocument.Known(Side, where + nameof(Side)), At ?? throw MezzanineDocument.Missing(where + nameof(At)),
            From ?? throw MezzanineDocument.Missing(where + nameof(From)), To ?? throw MezzanineDocument.Missing(where + nameof(To)),
            Width ?? throw MezzanineDocument.Missing(where + nameof(Width))) { InAisle = InAisle ?? false };
    }
}
