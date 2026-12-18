using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the versioned persistence DTO of a MEZZANINE, in the slot <c>Mezzanine</c> of the design wrapper. It keeps the
    /// INTENTION, the floor the page «Mezzanine» describes; its layout, its plan and its BOM are computed from it and never stored. The model
    /// is the document of the picking tower (ADR-0073).
    ///
    /// <para><b>A mirror, field by field.</b> The floor is an immutable positional record, so the document copies each field under a name of
    /// its own on disk. The names written here are FROZEN: a rename orphans every mezzanine saved. A guard test fills every property of the
    /// floor with a value of its own and reads it back, so a field added to the floor and forgotten here fails the build instead of being
    /// dropped on save.</para>
    ///
    /// <para><b>Nullable fields, fail closed.</b> A field missing from the JSON is told apart from a zero: a required one missing makes the
    /// document unreadable (<see cref="ToDomain"/> throws), never a floor of zeros. Unknown fields survive a load and save (I-11); a document
    /// of a higher MAJOR is refused by <see cref="SchemaGuard"/>. The enums are written by the NAME of their value (the store writes enums as
    /// text), so the names of <see cref="MezzanineDeckType"/>, <see cref="MezzanineSupport"/>, <see cref="MezzanineAccessType"/> and
    /// <see cref="MezzanineSide"/> are FROZEN too.</para>
    /// </summary>
    public sealed class MezzanineDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;

        public string Name { get; set; }

        public double? Length { get; set; }

        public double? Width { get; set; }

        public double? Elevation { get; set; }

        public MezzanineDeckType? Deck { get; set; }

        public double? PanelLength { get; set; }

        public double? PanelWidth { get; set; }

        public MezzanineSupport? Support { get; set; }

        public double? ColumnSpanX { get; set; }

        public double? ColumnSpanY { get; set; }

        public double? JoistSpacing { get; set; }

        public bool? GuardrailFront { get; set; }

        public bool? GuardrailRight { get; set; }

        public bool? GuardrailBack { get; set; }

        public bool? GuardrailLeft { get; set; }

        public double? PostSpacing { get; set; }

        public double? StairMaxRiser { get; set; }

        public double? StairTread { get; set; }

        public List<MezzanineAccessDocument> Accesses { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>The document of a floor; <paramref name="source"/>, a document loaded before, gives its unknown fields and a non-downgraded version.</summary>
        public static MezzanineDocument FromDomain(MezzanineFloor floor, MezzanineDocument source = null)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));
            return new MezzanineDocument
            {
                SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source?.SchemaVersion, CurrentSchemaVersion),
                ExtensionData = source?.ExtensionData,
                Name = floor.Name,
                Length = floor.Length,
                Width = floor.Width,
                Elevation = floor.Elevation,
                Deck = floor.Deck,
                PanelLength = floor.PanelLength,
                PanelWidth = floor.PanelWidth,
                Support = floor.Support,
                ColumnSpanX = floor.ColumnSpanX,
                ColumnSpanY = floor.ColumnSpanY,
                JoistSpacing = floor.JoistSpacing,
                GuardrailFront = floor.GuardrailFront,
                GuardrailRight = floor.GuardrailRight,
                GuardrailBack = floor.GuardrailBack,
                GuardrailLeft = floor.GuardrailLeft,
                PostSpacing = floor.PostSpacing,
                StairMaxRiser = floor.StairMaxRiser,
                StairTread = floor.StairTread,
                Accesses = AccessesOf(floor, source),
            };
        }

        /// <summary>
        /// The text of the refusal when a later version kept, inside an access, fields this one does not know and the page changed which
        /// accesses there are: carrying them to another access would be a guess, dropping them a loss (review of I-78 Lote 4).
        /// </summary>
        public const string NestedUnknownText =
            "Este mezzanine lo guardó una versión más nueva de RackCad, con datos en sus accesos que esta versión no conoce. Para no perderlos, "
            + "deja los mismos accesos, en el mismo orden, o cámbialos con esa versión.";

        // The accesses of the floor. The fields a later version keeps in an access survive when the page keeps the same accesses (the same
        // count and the same type at each place, the usual update of a size or a height); when it changed them, nothing is guessed: refused.
        private static List<MezzanineAccessDocument> AccessesOf(MezzanineFloor floor, MezzanineDocument source)
        {
            var accesses = floor.AccessesOrEmpty;
            var kept = source?.Accesses;
            var keeps = kept != null && kept.Any(access => access?.ExtensionData != null && access.ExtensionData.Count > 0);
            if (!keeps) return accesses.Select(access => MezzanineAccessDocument.FromDomain(access)).ToList();

            var same = kept.Count == accesses.Count && kept.Select((access, i) => access != null && access.Type == accesses[i].Type).All(match => match);
            if (!same) throw new InvalidOperationException(NestedUnknownText);
            return accesses.Select((access, i) => MezzanineAccessDocument.FromDomain(access, kept[i].ExtensionData)).ToList();
        }

        /// <summary>The floor this document describes; a required field missing, or a value this version does not know, throws <see cref="InvalidOperationException"/>.</summary>
        public MezzanineFloor ToDomain()
        {
            if (Accesses == null) throw Missing(nameof(Accesses));
            var accesses = new List<MezzanineAccess>(Accesses.Count);
            for (var i = 0; i < Accesses.Count; i++)
            {
                if (Accesses[i] == null) throw Missing(nameof(Accesses) + "[" + i + "]");
                accesses.Add(Accesses[i].ToDomain(nameof(Accesses) + "[" + i + "]"));
            }

            return new MezzanineFloor(
                Name,
                Length ?? throw Missing(nameof(Length)),
                Width ?? throw Missing(nameof(Width)),
                Elevation ?? throw Missing(nameof(Elevation)),
                Known(Deck ?? throw Missing(nameof(Deck)), nameof(Deck)),
                PanelLength ?? throw Missing(nameof(PanelLength)),
                PanelWidth ?? throw Missing(nameof(PanelWidth)),
                Known(Support ?? throw Missing(nameof(Support)), nameof(Support)),
                ColumnSpanX ?? throw Missing(nameof(ColumnSpanX)),
                ColumnSpanY ?? throw Missing(nameof(ColumnSpanY)),
                JoistSpacing ?? throw Missing(nameof(JoistSpacing)),
                GuardrailFront ?? throw Missing(nameof(GuardrailFront)),
                GuardrailRight ?? throw Missing(nameof(GuardrailRight)),
                GuardrailBack ?? throw Missing(nameof(GuardrailBack)),
                GuardrailLeft ?? throw Missing(nameof(GuardrailLeft)),
                PostSpacing ?? throw Missing(nameof(PostSpacing)),
                StairMaxRiser ?? throw Missing(nameof(StairMaxRiser)),
                StairTread ?? throw Missing(nameof(StairTread)),
                accesses);
        }

        internal static InvalidOperationException Missing(string field) =>
            new InvalidOperationException("Los datos del mezzanine no tienen el campo «" + field + "»: no se leen.");

        // The store also reads a number for an enum: a value this version does not name is refused, never taken for another.
        internal static T Known<T>(T value, string field) where T : struct, Enum =>
            Enum.IsDefined(typeof(T), value)
                ? value
                : throw new InvalidOperationException("Los datos del mezzanine tienen en «" + field + "» un valor que esta versión no conoce: no se leen.");
    }

    /// <summary>I-78 (Lote 4): one access of a persisted floor. Its names on disk are FROZEN.</summary>
    public sealed class MezzanineAccessDocument
    {
        public MezzanineAccessType? Type { get; set; }

        public MezzanineSide? Side { get; set; }

        public double? Offset { get; set; }

        public double? Width { get; set; }

        /// <summary>JSON fields of a later version this build does not know, preserved while the access stays the same access.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        public static MezzanineAccessDocument FromDomain(MezzanineAccess access, Dictionary<string, JsonElement> unknown = null) => new MezzanineAccessDocument
        {
            Type = access.Type,
            Side = access.Side,
            Offset = access.Offset,
            Width = access.Width,
            ExtensionData = unknown,
        };

        internal MezzanineAccess ToDomain(string where) => new MezzanineAccess(
            MezzanineDocument.Known(Type ?? throw MezzanineDocument.Missing(where + "." + nameof(Type)), where + "." + nameof(Type)),
            MezzanineDocument.Known(Side ?? throw MezzanineDocument.Missing(where + "." + nameof(Side)), where + "." + nameof(Side)),
            Offset ?? throw MezzanineDocument.Missing(where + "." + nameof(Offset)),
            Width ?? throw MezzanineDocument.Missing(where + "." + nameof(Width)));
    }
}
