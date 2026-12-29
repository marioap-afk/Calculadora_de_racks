using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>A beam of the drawing: its identity, its name and, when its data are read, the beam.</summary>
    public sealed record SteelBeamOfDrawing(string RackId, string Name, SteelBeam Beam);

    /// <summary>A template of beams of the drawing, and the beams that follow it.</summary>
    public sealed record SteelBeamTemplateEntry(SteelBeamTemplate Template, IReadOnlyList<SteelBeamOfDrawing> Beams)
    {
        /// <summary>«la usan 3 vigas».</summary>
        public string UsesText => Beams.Count == 0 ? "no la usa ninguna viga" : Beams.Count == 1 ? "la usa 1 viga" : "la usan " + Beams.Count + " vigas";
    }

    /// <summary>
    /// I-88 (ADR-0085 §6): the templates of beams of a drawing. The register has them; a beam carries a copy of the content of the one it follows and its id, so it is drawn and
    /// counted alone. One that a beam carries and the register does not have (a beam brought from another drawing) is a template of the drawing too.
    /// </summary>
    public static class SteelBeamTemplates
    {
        public const int MostName = 60;

        public static bool SameId(string one, string other) => !string.IsNullOrWhiteSpace(one) && string.Equals(one.Trim(), other?.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>A beam of the drawing by the design of its envelope; without its data when they are not read.</summary>
        public static SteelBeamOfDrawing BeamOf(string rackId, string name, string designJson)
        {
            try
            {
                return new SteelBeamOfDrawing(rackId, (name ?? string.Empty).Trim(), SteelBeamDesign.Read(designJson).SteelBeam);
            }
            catch (InvalidOperationException)
            {
                return new SteelBeamOfDrawing(rackId, (name ?? string.Empty).Trim(), null);
            }
        }

        /// <summary>The template a beam carries, as it carries it; null when it follows none.</summary>
        public static SteelBeamTemplate CarriedBy(SteelBeam beam) =>
            string.IsNullOrWhiteSpace(beam?.TemplateId) ? null : new SteelBeamTemplate(beam.TemplateId, string.IsNullOrWhiteSpace(beam.TemplateName) ? "Plantilla de viga" : beam.TemplateName, beam.Content);

        /// <summary>The templates of the register and the ones the beams bring, by name, each with the beams that follow it.</summary>
        public static IReadOnlyList<SteelBeamTemplateEntry> Of(DrawingTemplatesRegister register, IReadOnlyList<SteelBeamOfDrawing> beams)
        {
            var templates = (register?.Beams ?? Array.Empty<SteelBeamTemplate>()).ToList();
            foreach (var carried in beams.Select(one => CarriedBy(one.Beam)).Where(template => template != null))
                if (!templates.Any(template => SameId(template.Id, carried.Id)) && register?.IsUnreadBeam(carried.Id) != true) templates.Add(carried);
            return templates.OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(template => new SteelBeamTemplateEntry(template, beams.Where(one => SameId(one.Beam?.TemplateId, template.Id)).OrderBy(one => one.Name, StringComparer.CurrentCultureIgnoreCase).ToArray()))
                .ToArray();
        }

        /// <summary>The beam following that template: its content is the one of the template, and its length and its name stay.</summary>
        public static SteelBeam Follow(SteelBeam beam, SteelBeamTemplate template) => beam with { Content = template.Content, TemplateId = template.Id, TemplateName = template.Name };

        /// <summary>The beam following none, as it is.</summary>
        public static SteelBeam LetGo(SteelBeam beam) => beam with { TemplateId = null, TemplateName = null };

        /// <summary>Why that name cannot be of a template, or null; <paramref name="id"/> is the template that takes it, which may keep the one it has.</summary>
        public static string NameRefusal(string name, string id, IEnumerable<SteelBeamTemplate> templates)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Escribe el nombre de la plantilla.";
            if (name.Trim().Length > MostName) return "El nombre de la plantilla tiene más de " + MostName + " letras.";
            return templates.Any(template => !SameId(template.Id, id) && string.Equals(template.Name.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase))
                ? "Ya hay otra plantilla de viga que se llama «" + name.Trim() + "»." : null;
        }
    }
}
