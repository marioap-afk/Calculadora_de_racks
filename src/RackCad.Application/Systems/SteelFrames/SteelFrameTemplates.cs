using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>A frame of the drawing: its identity, its name and, when its data are read, the frame.</summary>
    public sealed record SteelFrameOfDrawing(string RackId, string Name, SteelFrame Frame);

    /// <summary>A template of frames of the drawing, and the frames that follow it.</summary>
    public sealed record SteelFrameTemplateEntry(SteelFrameTemplate Template, IReadOnlyList<SteelFrameOfDrawing> Frames)
    {
        /// <summary>«la usan 3 marcos».</summary>
        public string UsesText => Frames.Count == 0 ? "no la usa ningún marco" : Frames.Count == 1 ? "la usa 1 marco" : "la usan " + Frames.Count + " marcos";
    }

    /// <summary>
    /// I-88 (ADR-0087 §6): the templates of frames of a drawing. The register has them; a frame carries a copy of the content of the one it follows and its id, so it is drawn and
    /// counted alone. One that a frame carries and the register does not have (a frame brought from another drawing) is a template of the drawing too.
    /// </summary>
    public static class SteelFrameTemplates
    {
        public const int MostName = 60;

        public static bool SameId(string one, string other) => !string.IsNullOrWhiteSpace(one) && string.Equals(one.Trim(), other?.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>A frame of the drawing by the design of its envelope; without its data when they are not read.</summary>
        public static SteelFrameOfDrawing FrameOf(string rackId, string name, string designJson)
        {
            try
            {
                return new SteelFrameOfDrawing(rackId, (name ?? string.Empty).Trim(), SteelFrameDesign.Read(designJson).SteelFrame);
            }
            catch (InvalidOperationException)
            {
                return new SteelFrameOfDrawing(rackId, (name ?? string.Empty).Trim(), null);
            }
        }

        /// <summary>The template a frame carries, as it carries it; null when it follows none.</summary>
        public static SteelFrameTemplate CarriedBy(SteelFrame frame) =>
            string.IsNullOrWhiteSpace(frame?.TemplateId) ? null : new SteelFrameTemplate(frame.TemplateId, string.IsNullOrWhiteSpace(frame.TemplateName) ? "Plantilla de marco" : frame.TemplateName, frame.Content);

        /// <summary>The templates of the register and the ones the frames bring, by name, each with the frames that follow it.</summary>
        public static IReadOnlyList<SteelFrameTemplateEntry> Of(DrawingTemplatesRegister register, IReadOnlyList<SteelFrameOfDrawing> frames)
        {
            var templates = (register?.Frames ?? Array.Empty<SteelFrameTemplate>()).ToList();
            foreach (var carried in frames.Select(one => CarriedBy(one.Frame)).Where(template => template != null))
                if (!templates.Any(template => SameId(template.Id, carried.Id)) && register?.IsUnreadFrame(carried.Id) != true) templates.Add(carried);
            return templates.OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(template => new SteelFrameTemplateEntry(template, frames.Where(one => SameId(one.Frame?.TemplateId, template.Id)).OrderBy(one => one.Name, StringComparer.CurrentCultureIgnoreCase).ToArray()))
                .ToArray();
        }

        /// <summary>The frame following that template: its content is the one of the template, and its height and its name stay.</summary>
        public static SteelFrame Follow(SteelFrame frame, SteelFrameTemplate template) => frame with { Content = template.Content, TemplateId = template.Id, TemplateName = template.Name };

        /// <summary>The frame following none, as it is.</summary>
        public static SteelFrame LetGo(SteelFrame frame) => frame with { TemplateId = null, TemplateName = null };

        /// <summary>Why that name cannot be of a template, or null; <paramref name="id"/> is the template that takes it, which may keep the one it has.</summary>
        public static string NameRefusal(string name, string id, IEnumerable<SteelFrameTemplate> templates)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Escribe el nombre de la plantilla.";
            if (name.Trim().Length > MostName) return "El nombre de la plantilla tiene más de " + MostName + " letras.";
            return templates.Any(template => !SameId(template.Id, id) && string.Equals(template.Name.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase))
                ? "Ya hay otra plantilla de marco que se llama «" + name.Trim() + "»." : null;
        }
    }
}
