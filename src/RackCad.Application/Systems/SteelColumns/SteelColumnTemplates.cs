using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>A column of the drawing: its identity, its name and, when its data are read, the column.</summary>
    public sealed record SteelColumnOfDrawing(string RackId, string Name, SteelColumn Column);

    /// <summary>A template of columns of the drawing, and the columns that follow it.</summary>
    public sealed record SteelColumnTemplateEntry(SteelColumnTemplate Template, IReadOnlyList<SteelColumnOfDrawing> Columns)
    {
        /// <summary>«la usan 3 columnas».</summary>
        public string UsesText => Columns.Count == 0 ? "no la usa ninguna columna" : Columns.Count == 1 ? "la usa 1 columna" : "la usan " + Columns.Count + " columnas";
    }

    /// <summary>
    /// I-88 (ADR-0086 §6): the templates of columns of a drawing. The register has them; a column carries a copy of the content of the one it follows and its id, so it is drawn and
    /// counted alone. One that a column carries and the register does not have (a column brought from another drawing) is a template of the drawing too.
    /// </summary>
    public static class SteelColumnTemplates
    {
        public const int MostName = 60;

        public static bool SameId(string one, string other) => !string.IsNullOrWhiteSpace(one) && string.Equals(one.Trim(), other?.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>A column of the drawing by the design of its envelope; without its data when they are not read.</summary>
        public static SteelColumnOfDrawing ColumnOf(string rackId, string name, string designJson)
        {
            try
            {
                return new SteelColumnOfDrawing(rackId, (name ?? string.Empty).Trim(), SteelColumnDesign.Read(designJson).SteelColumn);
            }
            catch (InvalidOperationException)
            {
                return new SteelColumnOfDrawing(rackId, (name ?? string.Empty).Trim(), null);
            }
        }

        /// <summary>The template a column carries, as it carries it; null when it follows none.</summary>
        public static SteelColumnTemplate CarriedBy(SteelColumn column) =>
            string.IsNullOrWhiteSpace(column?.TemplateId) ? null : new SteelColumnTemplate(column.TemplateId, string.IsNullOrWhiteSpace(column.TemplateName) ? "Plantilla de columna" : column.TemplateName, column.Content);

        /// <summary>The templates of the register and the ones the columns bring, by name, each with the columns that follow it.</summary>
        public static IReadOnlyList<SteelColumnTemplateEntry> Of(DrawingTemplatesRegister register, IReadOnlyList<SteelColumnOfDrawing> columns)
        {
            var templates = (register?.Columns ?? Array.Empty<SteelColumnTemplate>()).ToList();
            foreach (var carried in columns.Select(one => CarriedBy(one.Column)).Where(template => template != null))
                if (!templates.Any(template => SameId(template.Id, carried.Id)) && register?.IsUnreadColumn(carried.Id) != true) templates.Add(carried);
            return templates.OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(template => new SteelColumnTemplateEntry(template, columns.Where(one => SameId(one.Column?.TemplateId, template.Id)).OrderBy(one => one.Name, StringComparer.CurrentCultureIgnoreCase).ToArray()))
                .ToArray();
        }

        /// <summary>The column following that template: its content is the one of the template, and its height and its name stay.</summary>
        public static SteelColumn Follow(SteelColumn column, SteelColumnTemplate template) => column with { Content = template.Content, TemplateId = template.Id, TemplateName = template.Name };

        /// <summary>The column following none, as it is.</summary>
        public static SteelColumn LetGo(SteelColumn column) => column with { TemplateId = null, TemplateName = null };

        /// <summary>Why that name cannot be of a template, or null; <paramref name="id"/> is the template that takes it, which may keep the one it has.</summary>
        public static string NameRefusal(string name, string id, IEnumerable<SteelColumnTemplate> templates)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Escribe el nombre de la plantilla.";
            if (name.Trim().Length > MostName) return "El nombre de la plantilla tiene más de " + MostName + " letras.";
            return templates.Any(template => !SameId(template.Id, id) && string.Equals(template.Name.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase))
                ? "Ya hay otra plantilla de columna que se llama «" + name.Trim() + "»." : null;
        }
    }
}
