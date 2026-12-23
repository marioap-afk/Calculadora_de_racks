using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073; schema 2.0 since Lote 7, ADR-0076): the versioned persistence DTO of a picking TOWER, in the slot
    /// <c>PickTower</c> of the design wrapper. It keeps the INTENTION, what the page describes; the views, the structure and the BOM are computed
    /// from it and never stored.
    ///
    /// <para><b>A mirror, field by field</b>, under names of its own on disk, FROZEN: a rename orphans every tower saved. A guard test fills
    /// every property of the tower with a value of its own and reads it back, so a field added and forgotten here fails the build.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A required field missing makes the document unreadable (<see cref="ToDomain"/> throws), never a
    /// tower of zeros; only <see cref="Name"/> and <see cref="DrawPallets"/> may be missing. Every front says its cells level by level, and one
    /// with more or less is refused too. The unknown fields of the tower itself survive a load and save; the ones inside a front, a cell, a bed
    /// or a tunnel do not, as in the other racks (I-11 is not recursive): a later version that adds one there has to raise the MAJOR. A document
    /// of a higher MAJOR is refused by <see cref="SchemaGuard"/>. A document of schema 1 is refused too (<see cref="IsFirstSchema"/>): that
    /// schema (a cross-section, the same in every front) was only written by the test versions of the first lots, never by a released RackCad,
    /// and says so instead of guessing a tower.</para>
    /// </summary>
    public sealed class PickTowerDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "2.0";

        public const string FirstSchemaText =
            "La torre es de la primera versión de prueba (un solo corte para todos los frentes) y esta ya no la abre: insértala otra vez desde «Torre de picking».";

        public string SchemaVersion { get; set; }

        public string Name { get; set; }

        public FrameConstruction? Construction { get; set; }

        /// <summary>Lote 11: the post of the catalog its headers have; written only when it is not the one of their type.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string PostId { get; set; }

        public double? Height { get; set; }

        /// <summary>
        /// Lote 8: the height follows the levels. Written only when it does: a tower saved before it has its height as written by hand, so opening
        /// it never changes it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsHeightCalculated { get; set; }

        public int? HeadersA { get; set; }

        public int? HeadersB { get; set; }

        public double? HeaderDepth { get; set; }

        public double? SeparatorDepth { get; set; }

        public bool? HasTunnel { get; set; }

        public double? TunnelWidth { get; set; }

        public double? TunnelClear { get; set; }

        public double? TunnelBeam { get; set; }

        /// <summary>Lote 8: the beam of the tunnels across; a tower saved before it had one beam for every tunnel.</summary>
        public double? CrossTunnelBeam { get; set; }

        public double? UpperHeaderDepth { get; set; }

        /// <summary>The depths written in «Avanzado»; empty when there is none.</summary>
        public List<PickTowerModuleDepthDocument> ModuleDepths { get; set; }

        /// <summary>Lote 11: the headers with a height of their own; written only when there is one.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PickTowerHeaderHeightDocument> HeaderHeights { get; set; }

        public double? PalletFront { get; set; }

        public double? PalletDepth { get; set; }

        public double? PalletHeight { get; set; }

        public double? FrontWidth { get; set; }

        /// <summary>
        /// Lote 15: the width follows the front of the pallet. Written only when it does: a tower saved before has its width as written, so opening it
        /// never changes it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsFrontWidthCalculated { get; set; }

        /// <summary>
        /// Lote 15: the derived posts go reinforced. Written only when they do: a tower saved before has them alone, and opens and draws as it was.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? DerivedPostReinforced { get; set; }

        /// <summary>
        /// Lote 15: how many dimensions, <see cref="Domain.Systems.Shared.DimensionDetail"/> as a number. Written only when it is not «Estándar», the
        /// ones a tower always drew: a tower saved before writes the same.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Dimensions { get; set; }

        /// <summary>Lote 15: the kinds of view with dimensions, <see cref="Domain.Systems.Shared.DimensionViewVisibility"/> as a number; null is all.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? DimensionViews { get; set; }

        public List<double> Levels { get; set; }

        public List<PickTowerFrontDocument> Fronts { get; set; }

        public List<PickTowerCrossTunnelDocument> CrossTunnels { get; set; }

        /// <summary>Lote 11: the floors of the aisles; written only when something of them was. A tower saved before has none.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerFloorsDocument Floors { get; set; }

        /// <summary>Lote 16 (ADR-0088): the steel of the tunnels; written only when it was on, or said something. A tower saved before has none.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerSteelDocument Steel { get; set; }

        public bool? DrawPallets { get; set; }

        /// <summary>Lote 8 (I-76): the cabecera template of the drawing its headers take; written only when there is one.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DrawingCabeceraTemplateDocument CabeceraTemplate { get; set; }

        /// <summary>
        /// Lote 8 (I-74, ADR-0064): the fields governed by a variable, under the name every system has. Written only when there is one, and then
        /// the wrapper is of the line of the links, which an earlier build refuses.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, SelectivePropertyValueDocument> PropertyValues { get; set; }

        /// <summary>
        /// Lote 9 (ADR-0081): the safety elements, in the shape every rack writes them. Written only when there is one: a tower saved before has
        /// none, and opens and draws as it was.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SafetySelectionDocument> SafetySelections { get; set; }

        internal bool CarriesLinks() => PropertyValues is { Count: > 0 };

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a tower; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static PickTowerDocument FromDomain(PickTowerRack rack, PickTowerDocument source = null)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            return new PickTowerDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = rack.Name,
                Construction = rack.Construction,
                PostId = rack.PostId,
                Height = rack.Height,
                IsHeightCalculated = rack.IsHeightCalculated ? true : null,
                HeadersA = rack.HeadersA,
                HeadersB = rack.HeadersB,
                HeaderDepth = rack.HeaderDepth,
                SeparatorDepth = rack.SeparatorDepth,
                HasTunnel = rack.HasTunnel,
                TunnelWidth = rack.TunnelWidth,
                TunnelClear = rack.TunnelClear,
                TunnelBeam = rack.TunnelBeam,
                CrossTunnelBeam = rack.CrossTunnelBeam,
                UpperHeaderDepth = rack.UpperHeaderDepth,
                ModuleDepths = (rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>())
                    .Select(depth => new PickTowerModuleDepthDocument { Index = depth.Index, Depth = depth.Depth }).ToList(),
                HeaderHeights = rack.HeaderHeights?.Count > 0
                    ? rack.HeaderHeights.Select(own => new PickTowerHeaderHeightDocument { Line = own.Header.Line, Zone = own.Header.Zone, Number = own.Header.Number, Height = own.Height }).ToList()
                    : null,
                PalletFront = rack.PalletFront,
                PalletDepth = rack.PalletDepth,
                PalletHeight = rack.PalletHeight,
                FrontWidth = rack.FrontWidth,
                IsFrontWidthCalculated = rack.IsFrontWidthCalculated ? true : null,
                DerivedPostReinforced = rack.DerivedPostReinforced ? true : null,
                Dimensions = rack.Dimensions == Domain.Systems.Shared.DimensionDetail.Standard ? null : (int)rack.Dimensions,
                DimensionViews = (int?)rack.DimensionViews,
                Levels = (rack.Levels ?? Array.Empty<double>()).ToList(),
                Fronts = (rack.Fronts ?? Array.Empty<PickTowerFront>()).Select(front => PickTowerFrontDocument.FromDomain(front, rack.LevelCount)).ToList(),
                CrossTunnels = (rack.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>())
                    .Select(tunnel => new PickTowerCrossTunnelDocument { Side = tunnel.Side, From = tunnel.From, To = tunnel.To }).ToList(),
                Floors = PickTowerFloorsDocument.FromDomain(rack.Floors),
                Steel = PickTowerSteelDocument.FromDomain(rack.Steel),
                DrawPallets = rack.DrawPallets,
                CabeceraTemplate = DrawingCabeceraTemplateDocument.From(rack.CabeceraTemplate),
                PropertyValues = ValueLinksJson.ToDocument(rack.ValueLinks),
                SafetySelections = rack.Safety?.Any(selection => selection != null) == true
                    ? rack.Safety.Where(selection => selection != null).Select(SafetySelectionDocument.From).ToList()
                    : null,
            };
        }

        /// <summary>The tower this document describes; schema 1 and a required field missing throw <see cref="InvalidOperationException"/>.</summary>
        public PickTowerRack ToDomain()
        {
            if (SchemaVersionPolicy.MajorOf(SchemaVersion) < SchemaVersionPolicy.MajorOf(CurrentSchemaVersion)) throw new InvalidOperationException(FirstSchemaText);
            var levels = Levels?.ToArray() ?? throw Missing(nameof(Levels));
            return new PickTowerRack
            {
                Name = Name ?? string.Empty,
                Construction = Known(Construction, nameof(Construction)),
                PostId = PostId,
                Height = Height ?? throw Missing(nameof(Height)),
                IsHeightCalculated = IsHeightCalculated ?? false,
                HeadersA = HeadersA ?? throw Missing(nameof(HeadersA)),
                HeadersB = HeadersB ?? throw Missing(nameof(HeadersB)),
                HeaderDepth = HeaderDepth ?? throw Missing(nameof(HeaderDepth)),
                SeparatorDepth = SeparatorDepth ?? throw Missing(nameof(SeparatorDepth)),
                HasTunnel = HasTunnel ?? throw Missing(nameof(HasTunnel)),
                TunnelWidth = TunnelWidth ?? throw Missing(nameof(TunnelWidth)),
                TunnelClear = TunnelClear ?? throw Missing(nameof(TunnelClear)),
                TunnelBeam = TunnelBeam ?? throw Missing(nameof(TunnelBeam)),
                CrossTunnelBeam = CrossTunnelBeam ?? TunnelBeam.Value,
                UpperHeaderDepth = UpperHeaderDepth ?? throw Missing(nameof(UpperHeaderDepth)),
                ModuleDepths = Each(ModuleDepths ?? throw Missing(nameof(ModuleDepths)), nameof(ModuleDepths), (depth, where) => new PickTowerModuleDepth(
                    depth.Index ?? throw Missing(where + nameof(depth.Index)), depth.Depth ?? throw Missing(where + nameof(depth.Depth)))),
                HeaderHeights = Each(HeaderHeights, nameof(HeaderHeights), (own, where) => new PickTowerHeaderHeight(
                    new PickTowerHeaderKey(own.Line ?? throw Missing(where + nameof(own.Line)), Known(own.Zone, where + nameof(own.Zone)),
                        own.Number ?? throw Missing(where + nameof(own.Number))), own.Height ?? throw Missing(where + nameof(own.Height)))),
                PalletFront = PalletFront ?? throw Missing(nameof(PalletFront)),
                PalletDepth = PalletDepth ?? throw Missing(nameof(PalletDepth)),
                PalletHeight = PalletHeight ?? throw Missing(nameof(PalletHeight)),
                FrontWidth = FrontWidth ?? throw Missing(nameof(FrontWidth)),
                IsFrontWidthCalculated = IsFrontWidthCalculated ?? false,
                DerivedPostReinforced = DerivedPostReinforced ?? false,
                Dimensions = Dimensions is { } detail ? Known((Domain.Systems.Shared.DimensionDetail?)detail, nameof(Dimensions)) : Domain.Systems.Shared.DimensionDetail.Standard,
                DimensionViews = (Domain.Systems.Shared.DimensionViewVisibility?)DimensionViews, // as the other systems: the number as it is
                Levels = levels,
                Fronts = Each(Fronts ?? throw Missing(nameof(Fronts)), nameof(Fronts), (front, where) => front.ToDomain(where, levels.Length + 1)),
                CrossTunnels = Each(CrossTunnels ?? throw Missing(nameof(CrossTunnels)), nameof(CrossTunnels), (tunnel, where) => new PickTowerCrossTunnel(
                    Known(tunnel.Side, where + nameof(tunnel.Side)), tunnel.From ?? throw Missing(where + nameof(tunnel.From)),
                    tunnel.To ?? throw Missing(where + nameof(tunnel.To)))),
                Floors = Floors?.ToDomain() ?? PickTowerFloors.Off,
                Steel = Steel?.ToDomain() ?? PickTowerSteel.Off,
                DrawPallets = DrawPallets ?? true,
                CabeceraTemplate = CabeceraTemplate?.ToDomain(admitsStructural: true),
                ValueLinks = LinksOf(PropertyValues),
                Safety = (SafetySelections ?? new List<SafetySelectionDocument>()).Where(selection => selection != null)
                    .Select(selection => selection.ToDomain()).ToList(),
            };
        }

        private static IDictionary<string, string> LinksOf(Dictionary<string, SelectivePropertyValueDocument> values)
        {
            if (values == null || values.Count == 0) return PickTowerRack.NoLinks;
            var links = new Dictionary<string, string>(StringComparer.Ordinal);
            ValueLinksJson.Put(links, values);
            return links;
        }

        /// <summary>
        /// Whether a design that could not be read is a tower of schema 1. Its fields have other shapes (its fronts are a number), so it fails
        /// before its version is asked for: the version is looked up in the text.
        /// </summary>
        internal static bool IsFirstSchema(string designJson)
        {
            try
            {
                using var design = JsonDocument.Parse(designJson, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                return Member(design.RootElement, nameof(RackProjectDocument.PickTower)) is JsonElement tower
                       && Member(tower, nameof(SchemaVersion)) is JsonElement { ValueKind: JsonValueKind.String } version
                       && SchemaVersionPolicy.MajorOf(version.GetString()) < SchemaVersionPolicy.MajorOf(CurrentSchemaVersion);
            }
            catch (JsonException)
            {
                return false;
            }

            static JsonElement? Member(JsonElement node, string name)
            {
                if (node.ValueKind != JsonValueKind.Object) return null;
                foreach (var member in node.EnumerateObject())
                    if (string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase)) return member.Value;
                return null;
            }
        }

        internal static IReadOnlyList<TOut> Each<TIn, TOut>(IReadOnlyList<TIn> items, string name, Func<TIn, string, TOut> read) where TIn : class
        {
            var result = new List<TOut>(items?.Count ?? 0);
            for (var i = 0; i < (items?.Count ?? 0); i++)
                result.Add(read(items[i] ?? throw Missing(name + "[" + i + "]"), name + "[" + i + "]."));
            return result;
        }

        internal static T Known<T>(T? value, string where) where T : struct, Enum
        {
            var known = value ?? throw Missing(where);
            if (!Enum.IsDefined(typeof(T), known))
                throw new InvalidOperationException("Los datos de la torre de picking tienen en «" + where + "» un valor que esta versión no conoce: no se leen.");
            return known;
        }

        internal static InvalidOperationException Missing(string field) =>
            new InvalidOperationException("Los datos de la torre de picking no tienen el campo «" + field + "»: no se leen.");
    }

    /// <summary>I-79 (Lote 7): a depth written in «Avanzado». Its names on disk are FROZEN.</summary>
    public sealed class PickTowerModuleDepthDocument
    {
        public int? Index { get; set; }

        public double? Depth { get; set; }
    }

    /// <summary>I-79 (Lote 11): a header with a height of its own. Its names on disk, and the ones of its zone, are FROZEN.</summary>
    public sealed class PickTowerHeaderHeightDocument
    {
        /// <summary>The line of posts, 0 before front 1.</summary>
        public int? Line { get; set; }

        public PickTowerHeaderZone? Zone { get; set; }

        /// <summary>Its number from there, 1 for the first one.</summary>
        public int? Number { get; set; }

        public double? Height { get; set; }
    }

    /// <summary>I-79 (Lote 7): a tunnel across. Its names on disk, and the ones of its side, are FROZEN.</summary>
    public sealed class PickTowerCrossTunnelDocument
    {
        public PickTowerSide? Side { get; set; }

        public int? From { get; set; }

        public int? To { get; set; }
    }

    /// <summary>I-79 (Lote 11): the floors of the aisles. Its names on disk, and the ones of its cover, are FROZEN.</summary>
    public sealed class PickTowerFloorsDocument
    {
        public bool? IsOn { get; set; }

        /// <summary>The elevation written for each level, the first one first; null where it has none of its own.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<double?> Elevations { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PickTowerFloorCellDocument> Without { get; set; }

        public double? BeamPeralte { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string EdgeBeamId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string InnerBeamId { get; set; }

        public int? Joists { get; set; }

        public PickTowerDeck? Deck { get; set; }

        public int? Rails { get; set; }

        public double? RailHeight { get; set; }

        internal static PickTowerFloorsDocument FromDomain(PickTowerFloors floors) => floors == null || floors.Equals(PickTowerFloors.Off) ? null : new PickTowerFloorsDocument
        {
            IsOn = floors.IsOn,
            Elevations = floors.Elevations?.Count > 0 ? floors.Elevations.ToList() : null,
            Without = floors.Without?.Count > 0 ? floors.Without.Select(cell => new PickTowerFloorCellDocument { Front = cell.Front, Level = cell.Level }).ToList() : null,
            BeamPeralte = floors.BeamPeralte,
            EdgeBeamId = floors.EdgeBeamId,
            InnerBeamId = floors.InnerBeamId,
            Joists = floors.Joists,
            Deck = floors.Deck,
            Rails = floors.Rails,
            RailHeight = floors.RailHeight,
        };

        internal PickTowerFloors ToDomain()
        {
            static InvalidOperationException Missing(string name) => PickTowerDocument.Missing(nameof(PickTowerDocument.Floors) + "." + name);
            return new PickTowerFloors
            {
                IsOn = IsOn ?? throw Missing(nameof(IsOn)),
                Elevations = Elevations?.ToArray() ?? Array.Empty<double?>(),
                Without = PickTowerDocument.Each(Without, nameof(PickTowerDocument.Floors) + "." + nameof(Without), (cell, where) => new PickTowerFloorCell(
                    cell.Front ?? throw PickTowerDocument.Missing(where + nameof(cell.Front)), cell.Level ?? throw PickTowerDocument.Missing(where + nameof(cell.Level)))),
                BeamPeralte = BeamPeralte ?? throw Missing(nameof(BeamPeralte)),
                EdgeBeamId = EdgeBeamId,
                InnerBeamId = InnerBeamId,
                Joists = Joists ?? throw Missing(nameof(Joists)),
                Deck = PickTowerDocument.Known(Deck, nameof(PickTowerDocument.Floors) + "." + nameof(Deck)),
                Rails = Rails ?? throw Missing(nameof(Rails)),
                RailHeight = RailHeight ?? throw Missing(nameof(RailHeight)),
            };
        }
    }

    /// <summary>I-79 (Lote 11): a level of an aisle with no floor. Its names on disk are FROZEN.</summary>
    public sealed class PickTowerFloorCellDocument
    {
        public int? Front { get; set; }

        /// <summary>1 for the first level over the floor.</summary>
        public int? Level { get; set; }
    }

    /// <summary>I-79 (Lote 7): a front of the tower. Its names on disk, and the ones of its use, are FROZEN.</summary>
    public sealed class PickTowerFrontDocument
    {
        public PickTowerFrontUse? Use { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Width { get; set; }

        public List<PickTowerCellDocument> Cells { get; set; }

        internal static PickTowerFrontDocument FromDomain(PickTowerFront front, int levels) => new PickTowerFrontDocument
        {
            Use = front.Use,
            Width = front.Width,
            Cells = Enumerable.Range(0, levels).Select(level => PickTowerCellDocument.FromDomain(front.At(level))).ToList(),
        };

        internal PickTowerFront ToDomain(string where, int levels)
        {
            var cells = PickTowerDocument.Each(Cells ?? throw PickTowerDocument.Missing(where + nameof(Cells)), where + nameof(Cells), (cell, at) => cell.ToDomain(at));
            if (cells.Count != levels)
                throw new InvalidOperationException("Los datos de la torre de picking tienen " + cells.Count + " celdas en «" + where + nameof(Cells)
                                                    + "» y la torre lleva " + levels + " por frente: no se leen.");
            return new PickTowerFront(PickTowerDocument.Known(Use, where + nameof(Use)), Width, cells);
        }
    }

    /// <summary>
    /// I-79 (Lote 7): one front on one level: a bed on each side, or one that crosses the tower. A side with nothing is not written. The names on
    /// disk, and the ones of the kinds (the store writes enums as text), are FROZEN.
    /// </summary>
    public sealed class PickTowerCellDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBedDocument A { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBedDocument B { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerThroughDocument Through { get; set; }

        internal static PickTowerCellDocument FromDomain(PickTowerCell cell)
        {
            cell ??= PickTowerCell.Empty;
            return new PickTowerCellDocument
            {
                A = PickTowerBedDocument.FromDomain(cell.On(PickTowerSide.A)),
                B = PickTowerBedDocument.FromDomain(cell.On(PickTowerSide.B)),
                Through = cell.Through == null ? null : new PickTowerThroughDocument { Pallets = cell.Through.Pallets, LoadedAtB = cell.Through.LoadedAtB },
            };
        }

        internal PickTowerCell ToDomain(string where) => new PickTowerCell(
            A?.ToDomain(where + nameof(A)) ?? PickTowerBed.Empty,
            B?.ToDomain(where + nameof(B)) ?? PickTowerBed.Empty,
            Through == null ? null : new PickTowerThroughBed(
                Through.Pallets ?? throw PickTowerDocument.Missing(where + nameof(Through) + ".Pallets"),
                Through.LoadedAtB ?? throw PickTowerDocument.Missing(where + nameof(Through) + ".LoadedAtB")));
    }

    /// <summary>I-79 (Lote 7): what one side of a cell carries.</summary>
    public sealed class PickTowerBedDocument
    {
        public PickTowerBedKind? Kind { get; set; }

        public int? Pallets { get; set; }

        internal static PickTowerBedDocument FromDomain(PickTowerBed bed) => bed.IsEmpty ? null : new PickTowerBedDocument { Kind = bed.Kind, Pallets = bed.Pallets };

        internal PickTowerBed ToDomain(string where) => new PickTowerBed(
            PickTowerDocument.Known(Kind, where + "." + nameof(Kind)), Pallets ?? throw PickTowerDocument.Missing(where + "." + nameof(Pallets)));
    }

    /// <summary>I-79 (Lote 7): a bed that crosses the tower.</summary>
    public sealed class PickTowerThroughDocument
    {
        public int? Pallets { get; set; }

        public bool? LoadedAtB { get; set; }
    }
}
