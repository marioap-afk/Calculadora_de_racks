using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073, decision D-25): the versioned persistence DTO of a picking TOWER, in the slot <c>PickTower</c> of the design
    /// wrapper. It keeps the INTENTION, the cross-section the page describes; the views, the structure and the BOM are computed from it and
    /// never stored.
    ///
    /// <para><b>A mirror, field by field.</b> The cross-section is made of immutable positional records, so the document copies each field
    /// under a name of its own on disk. The names written here are FROZEN: a rename orphans every tower saved. A guard test fills every
    /// property of the section with a value of its own and reads it back, so a field added to the section and forgotten here fails the build
    /// instead of being dropped on save.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A field missing from the JSON is told apart from a zero: a required one missing makes the
    /// document unreadable (<see cref="ToDomain"/> throws), never a tower of zeros. The three that came with Lote 2 and 3 (front width, header
    /// depths) fall back to the defaults of the section. Unknown fields survive a load and save (I-11); a document of a higher MAJOR is
    /// refused by <see cref="SchemaGuard"/>.</para>
    /// </summary>
    public sealed class PickTowerDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;

        public string Name { get; set; }

        public int? Fronts { get; set; }

        public double? FrontWidth { get; set; }

        public double? LoadHeight { get; set; }

        public double? LeftBlockDepth { get; set; }

        public double? TunnelWidth { get; set; }

        public double? TunnelClearHeight { get; set; }

        public double? TunnelBeamDepth { get; set; }

        public double? RightBlockDepth { get; set; }

        public double? HeaderDepth { get; set; }

        public double? BeamHeaderDepth { get; set; }

        public List<PickTowerLevelDocument> Levels { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a section; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static PickTowerDocument FromDomain(PickTowerSection section, PickTowerDocument source = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            return new PickTowerDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = section.Name,
                Fronts = section.Fronts,
                FrontWidth = section.FrontWidth,
                LoadHeight = section.LoadHeight,
                LeftBlockDepth = section.LeftBlockDepth,
                TunnelWidth = section.TunnelWidth,
                TunnelClearHeight = section.TunnelClearHeight,
                TunnelBeamDepth = section.TunnelBeamDepth,
                RightBlockDepth = section.RightBlockDepth,
                HeaderDepth = section.HeaderDepth,
                BeamHeaderDepth = section.BeamHeaderDepth,
                Levels = section.LevelsOrEmpty.Select(PickTowerLevelDocument.FromDomain).ToList(),
            };
        }

        /// <summary>The section this document describes; a required field missing throws <see cref="InvalidOperationException"/>.</summary>
        public PickTowerSection ToDomain()
        {
            if (Levels == null) throw Missing("Levels");
            var levels = new List<PickTowerLevel>(Levels.Count);
            for (var i = 0; i < Levels.Count; i++)
            {
                if (Levels[i] == null) throw Missing("Levels[" + i + "]");
                levels.Add(Levels[i].ToDomain(i));
            }

            return new PickTowerSection(
                Name,
                Fronts ?? throw Missing(nameof(Fronts)),
                LoadHeight ?? throw Missing(nameof(LoadHeight)),
                LeftBlockDepth ?? throw Missing(nameof(LeftBlockDepth)),
                TunnelWidth ?? throw Missing(nameof(TunnelWidth)),
                TunnelClearHeight ?? throw Missing(nameof(TunnelClearHeight)),
                TunnelBeamDepth ?? throw Missing(nameof(TunnelBeamDepth)),
                RightBlockDepth ?? throw Missing(nameof(RightBlockDepth)),
                levels)
            {
                FrontWidth = FrontWidth ?? PickTowerSection.DefaultFrontWidth,
                HeaderDepth = HeaderDepth ?? PickTowerSection.DefaultHeaderDepth,
                BeamHeaderDepth = BeamHeaderDepth ?? PickTowerSection.DefaultBeamHeaderDepth,
            };
        }

        internal static InvalidOperationException Missing(string field) =>
            new InvalidOperationException("Los datos de la torre de picking no tienen el campo «" + field + "»: no se leen.");
    }

    /// <summary>I-79 (Lote 4): one level of the persisted cross-section. Its names on disk are FROZEN.</summary>
    public sealed class PickTowerLevelDocument
    {
        public double? Elevation { get; set; }

        public double? PositionDepth { get; set; }

        public PickTowerLaneDocument Left { get; set; }

        public PickTowerLaneDocument Right { get; set; }

        public static PickTowerLevelDocument FromDomain(PickTowerLevel level) => new PickTowerLevelDocument
        {
            Elevation = level.Elevation,
            PositionDepth = level.PositionDepth,
            Left = PickTowerLaneDocument.FromDomain(level.Left),
            Right = PickTowerLaneDocument.FromDomain(level.Right),
        };

        internal PickTowerLevel ToDomain(int index)
        {
            var where = "Levels[" + index + "].";
            return new PickTowerLevel(
                Elevation ?? throw PickTowerDocument.Missing(where + nameof(Elevation)),
                PositionDepth ?? throw PickTowerDocument.Missing(where + nameof(PositionDepth)),
                (Left ?? throw PickTowerDocument.Missing(where + nameof(Left))).ToDomain(where + nameof(Left)),
                (Right ?? throw PickTowerDocument.Missing(where + nameof(Right))).ToDomain(where + nameof(Right)));
        }
    }

    /// <summary>
    /// I-79 (Lote 4): the lane of one side of a persisted level. <see cref="Type"/> is written by the NAME of its value (the store writes
    /// enums as text), so the names of <see cref="PickTowerLaneType"/> are FROZEN.
    /// </summary>
    public sealed class PickTowerLaneDocument
    {
        public PickTowerLaneType? Type { get; set; }

        public int? Positions { get; set; }

        public static PickTowerLaneDocument FromDomain(PickTowerLane lane) => new PickTowerLaneDocument
        {
            Type = (lane ?? PickTowerLane.Empty).Type,
            Positions = (lane ?? PickTowerLane.Empty).Positions,
        };

        internal PickTowerLane ToDomain(string where)
        {
            var type = Type ?? throw PickTowerDocument.Missing(where + "." + nameof(Type));
            if (!Enum.IsDefined(typeof(PickTowerLaneType), type))
                throw new InvalidOperationException("Los datos de la torre de picking tienen un tipo de carril que esta versión no conoce en «" + where + "»: no se leen.");
            return new PickTowerLane(type, Positions ?? throw PickTowerDocument.Missing(where + "." + nameof(Positions)));
        }
    }
}
