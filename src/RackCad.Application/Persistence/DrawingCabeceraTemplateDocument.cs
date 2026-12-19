using System;
using System.Text.Json.Serialization;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-76: a cabecera template of the drawing as it is persisted, the same in the rack that uses it and in the register of the drawing
    /// (<see cref="DrawingTemplatesDocument"/>).
    /// </summary>
    public sealed class DrawingCabeceraTemplateDocument
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>The height is the one of each post. Absent = the height of the recipe, fixed.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? EachPostHeight { get; set; }

        /// <summary>I-74 Lote 25: the posts take the peralte of the recipe. Absent = the one of each rack (what every template had before).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? OwnPostPeralte { get; set; }

        public RackFrameProjectDocument Cabecera { get; set; }

        /// <summary>Null for a template that cannot be used (no id, no recipe): it is not written.</summary>
        public static DrawingCabeceraTemplateDocument From(DrawingCabeceraTemplate template)
            => template?.Cabecera == null || string.IsNullOrWhiteSpace(template.Id)
                ? null
                : new DrawingCabeceraTemplateDocument
                {
                    Id = template.Id.Trim(),
                    Name = template.Name?.Trim(),
                    EachPostHeight = template.EachPostHeight ? true : (bool?)null,
                    OwnPostPeralte = template.OwnPostPeralte ? true : (bool?)null,
                    Cabecera = RackFrameProjectDocument.FromConfiguration(template.Cabecera),
                };

        /// <summary>Null for a document without id or recipe. <paramref name="admitsStructural"/>: whether the line of the carrier admits a structural cabecera (ADR-0054).</summary>
        public DrawingCabeceraTemplate ToDomain(bool admitsStructural)
        {
            if (Cabecera == null || string.IsNullOrWhiteSpace(Id)) return null;
            var name = Name?.Trim();
            return new DrawingCabeceraTemplate
            {
                Id = Id.Trim(),
                Name = string.IsNullOrEmpty(name) ? "Sin nombre" : name,
                EachPostHeight = EachPostHeight == true,
                OwnPostPeralte = OwnPostPeralte == true,
                Cabecera = StructuralSystemSchema.ReadCabecera(Cabecera, admitsStructural),
            };
        }
    }
}
