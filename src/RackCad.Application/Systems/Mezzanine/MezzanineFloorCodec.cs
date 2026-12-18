using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 3 (ADR-0074): the design of a mezzanine floor as the text its block keeps in the drawing, so the page «Mezzanine» opens it
    /// again and updates it in place. A document of its own (<see cref="Schema"/>), with names in PascalCase and the choices by name, never by
    /// number, so a reordered enum never changes what a drawing says. The format is its own and not the domain record: the record may grow
    /// and the text stays readable. Pure.
    /// </summary>
    /// <remarks>
    /// The document carries the <c>Id</c> of the design (a GUID given when the block is inserted, kept when it is updated): «Actualizar en
    /// el dibujo» only redraws the block whose design is the one the page brought or inserted, never another floor with the same name. A
    /// field this version does not know makes the text unreadable: a new field is a new version of <see cref="Schema"/>, so an older RackCad
    /// never updates a block and drops what it did not read.
    /// </remarks>
    public static class MezzanineFloorCodec
    {
        /// <summary>The name and version of the document; a text without it, or with another, is not read.</summary>
        public const string Schema = "rackcad-mezzanine/v1";

        public const string NotADesignText = "El bloque no guarda un mezzanine de RackCad que esta versión sepa leer.";

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNameCaseInsensitive = false,
            NumberHandling = JsonNumberHandling.Strict,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        };

        /// <summary>The text of <paramref name="floor"/>, the design <paramref name="id"/> (never empty).</summary>
        public static string Write(MezzanineFloor floor, Guid id)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));
            if (id == Guid.Empty) throw new ArgumentException("A design needs its id.", nameof(id));
            var document = new MezzanineDocument
            {
                Schema = Schema,
                Id = id.ToString("D"),
                Floor = new FloorText
                {
                    Name = floor.Name ?? string.Empty,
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
                    Accesses = floor.AccessesOrEmpty.Where(a => a != null)
                        .Select(a => new AccessText { Type = a.Type, Side = a.Side, Offset = a.Offset, Width = a.Width }).ToList(),
                },
            };
            return JsonSerializer.Serialize(document, Options);
        }

        /// <summary>
        /// The floor the text keeps, and its design <paramref name="id"/>; null (and an empty id), with <paramref name="problem"/> saying why,
        /// when it is empty, not JSON, of another document or version, without its id, with a field or a choice this version does not know.
        /// A number that is missing reads as 0: the page then says it, as if typed.
        /// </summary>
        public static MezzanineFloor Read(string text, out Guid id, out string problem)
        {
            id = Guid.Empty;
            problem = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                problem = NotADesignText;
                return null;
            }

            MezzanineDocument document;
            try
            {
                document = JsonSerializer.Deserialize<MezzanineDocument>(text, Options);
            }
            catch (JsonException)
            {
                problem = NotADesignText;
                return null;
            }

            var floor = document?.Floor;
            if (document == null || !string.Equals(document.Schema, Schema, StringComparison.Ordinal) || floor == null
                || !Guid.TryParseExact(document.Id ?? string.Empty, "D", out var design) || design == Guid.Empty)
            {
                problem = NotADesignText;
                return null;
            }

            var accesses = (floor.Accesses ?? new List<AccessText>()).Where(a => a != null)
                .Select(a => new MezzanineAccess(a.Type, a.Side, a.Offset, a.Width)).ToList();
            if (!Known(floor.Deck) || !Known(floor.Support) || accesses.Any(a => !Known(a.Type) || !Known(a.Side)))
            {
                problem = NotADesignText;
                return null;
            }

            id = design;
            return new MezzanineFloor(floor.Name ?? string.Empty, floor.Length, floor.Width, floor.Elevation, floor.Deck, floor.PanelLength,
                floor.PanelWidth, floor.Support, floor.ColumnSpanX, floor.ColumnSpanY, floor.JoistSpacing, floor.GuardrailFront,
                floor.GuardrailRight, floor.GuardrailBack, floor.GuardrailLeft, floor.PostSpacing, floor.StairMaxRiser, floor.StairTread,
                accesses);
        }

        private static bool Known<T>(T value) where T : struct, Enum => Enum.IsDefined(typeof(T), value);

        // ------------------------------------------------------------------ the format on disk (do not rename: drawings keep these names)

        private sealed class MezzanineDocument
        {
            public string Schema { get; set; }

            public string Id { get; set; }

            public FloorText Floor { get; set; }
        }

        private sealed class FloorText
        {
            public string Name { get; set; }

            public double Length { get; set; }

            public double Width { get; set; }

            public double Elevation { get; set; }

            public MezzanineDeckType Deck { get; set; }

            public double PanelLength { get; set; }

            public double PanelWidth { get; set; }

            public MezzanineSupport Support { get; set; }

            public double ColumnSpanX { get; set; }

            public double ColumnSpanY { get; set; }

            public double JoistSpacing { get; set; }

            public bool GuardrailFront { get; set; }

            public bool GuardrailRight { get; set; }

            public bool GuardrailBack { get; set; }

            public bool GuardrailLeft { get; set; }

            public double PostSpacing { get; set; }

            public double StairMaxRiser { get; set; }

            public double StairTread { get; set; }

            public List<AccessText> Accesses { get; set; }
        }

        private sealed class AccessText
        {
            public MezzanineAccessType Type { get; set; }

            public MezzanineSide Side { get; set; }

            public double Offset { get; set; }

            public double Width { get; set; }
        }
    }
}
