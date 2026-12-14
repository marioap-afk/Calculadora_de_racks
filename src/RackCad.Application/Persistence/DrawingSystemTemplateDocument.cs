using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-76: a frente or level template of the drawing as it is persisted, the same in the rack that uses it and in the register of the drawing
    /// (<see cref="DrawingTemplatesDocument.Sistemas"/>). Its levels are written as the cells of a rack are.
    /// </summary>
    public sealed class DrawingSystemTemplateDocument
    {
        public const string FrenteKind = "Frente";

        public const string NivelKind = "Nivel";

        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary><see cref="FrenteKind"/> or <see cref="NivelKind"/>.</summary>
        public string Kind { get; set; }

        /// <summary>Frente only: its «larguero a piso». Not written for a level.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? FloorBeam { get; set; }

        /// <summary>Frente only: the elevation of that larguero (in). Not written for a level.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? FloorBeamRise { get; set; }

        public List<SelectiveCellDocument> Levels { get; set; } = new List<SelectiveCellDocument>();

        /// <summary>Null for a template that cannot be used: it is not written.</summary>
        public static DrawingSystemTemplateDocument From(DrawingSystemTemplate template)
        {
            if (!SelectiveSystemTemplates.IsUsable(template)) return null;
            var frente = template.Kind == DrawingSystemTemplateKind.Frente;
            return new DrawingSystemTemplateDocument
            {
                Id = template.Id.Trim(),
                Name = template.Name?.Trim(),
                Kind = frente ? FrenteKind : NivelKind,
                FloorBeam = frente ? template.FloorBeam : (bool?)null,
                FloorBeamRise = frente ? template.FloorBeamRise : (double?)null,
                Levels = template.Levels.Select(SelectiveSystemTemplates.CopyLevel).Select(SelectiveCellDocument.From).ToList(),
            };
        }

        /// <summary>Null for a document that is not a template this build can use (no id, a kind it does not know, a level that is not whole).</summary>
        public DrawingSystemTemplate ToDomain()
        {
            if (string.IsNullOrWhiteSpace(Id)) return null;
            DrawingSystemTemplateKind kind;
            if (string.Equals(Kind?.Trim(), FrenteKind, StringComparison.OrdinalIgnoreCase)) kind = DrawingSystemTemplateKind.Frente;
            else if (string.Equals(Kind?.Trim(), NivelKind, StringComparison.OrdinalIgnoreCase)) kind = DrawingSystemTemplateKind.Nivel;
            else return null;

            var name = Name?.Trim();
            var template = new DrawingSystemTemplate
            {
                Id = Id.Trim(),
                Name = string.IsNullOrEmpty(name) ? "Sin nombre" : name,
                Kind = kind,
                FloorBeam = kind == DrawingSystemTemplateKind.Frente && FloorBeam == true,
                FloorBeamRise = kind == DrawingSystemTemplateKind.Frente && FloorBeamRise.HasValue ? FloorBeamRise.Value : SelectiveRackDefaults.DefaultFloorBeamRise,
            };
            foreach (var level in Levels ?? Enumerable.Empty<SelectiveCellDocument>())
            {
                if (level == null) return null;
                template.Levels.Add(SelectiveSystemTemplates.CopyLevel(level.ToDomain()));
            }

            return SelectiveSystemTemplates.IsUsable(template) ? template : null;
        }
    }
}
