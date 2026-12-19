using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What the variables of the drawing give to a template of the drawing (I-74 Lote 21, ADR-0066), with the one resolver of the racks: a template
    /// with no links is returned as it is, and one whose links give no value is refused with the reason, never left with the number it had. The links
    /// it is left with go out apart: a variable that takes a level away takes the ones of that level too, as in a rack.
    /// </summary>
    public static class TemplateEffectiveDesign
    {
        /// <summary>The cabecera template with the values of its variables; the result has no links.</summary>
        public static EffectiveDesignResult<DrawingCabeceraTemplate> Resolve(
            DrawingCabeceraTemplate template, TemplateLinks links, ProjectVariablesReadResult registry, RackCatalog catalog)
            => Resolve(template, links, registry, catalog, out _);

        /// <summary>The same, with the links it is left with.</summary>
        public static EffectiveDesignResult<DrawingCabeceraTemplate> Resolve(
            DrawingCabeceraTemplate template, TemplateLinks links, ProjectVariablesReadResult registry, RackCatalog catalog, out TemplateLinks left)
        {
            left = links ?? TemplateLinks.None;
            var copy = DrawingCabeceraTemplates.CopyOf(template);
            if (links == null || links.IsEmpty || copy?.Cabecera == null) return EffectiveDesignResult<DrawingCabeceraTemplate>.Of(copy);
            if (links.Properties.Where(property => !CabeceraTemplateLinks.Takes(copy, property)).Select(property => (PropertyId?)property).FirstOrDefault() is { } wrong)
                return EffectiveDesignResult<DrawingCabeceraTemplate>.Failed(CabeceraTemplateLinks.RefusalText(copy, wrong));
            links.PutIn(copy.Cabecera);
            var effective = CabeceraEffectiveDesign.Resolve(copy.Cabecera, registry, catalog);
            if (effective.IsSuccess) left = TemplateLinks.OfRecipe(effective.Design);
            return effective.As(cabecera => DrawingCabeceraTemplates.CopyOf(
                new DrawingCabeceraTemplate { Id = copy.Id, Name = copy.Name, EachPostHeight = copy.EachPostHeight, OwnPostPeralte = copy.OwnPostPeralte, Cabecera = cabecera }));
        }

        /// <summary>The frente or level template with the values of its variables.</summary>
        public static EffectiveDesignResult<DrawingSystemTemplate> Resolve(
            DrawingSystemTemplate template, TemplateLinks links, ProjectVariablesReadResult registry, RackCatalog catalog)
            => Resolve(template, links, registry, catalog, out _);

        /// <summary>The same, with the links it is left with.</summary>
        public static EffectiveDesignResult<DrawingSystemTemplate> Resolve(
            DrawingSystemTemplate template, TemplateLinks links, ProjectVariablesReadResult registry, RackCatalog catalog, out TemplateLinks left)
        {
            left = links ?? TemplateLinks.None;
            var copy = SelectiveSystemTemplates.CopyOf(template);
            if (left.IsEmpty || copy == null) return EffectiveDesignResult<DrawingSystemTemplate>.Of(copy);
            var effective = EffectiveDesigns.Resolve(LinkedRackDesign.Of(copy, links), registry, catalog);
            if (!effective.IsSuccess && SystemTemplateLinkedProperties.WithoutMissingLevels(copy, links) is var own && !own.SameAs(links))
            {
                // A build before this one took a level away and left the link: it governs nothing, and no field of the page shows it.
                if (EffectiveDesigns.Resolve(LinkedRackDesign.Of(copy, own), registry, catalog) is { IsSuccess: true } rest) effective = rest;
            }

            if (effective.IsSuccess) left = TemplateLinks.Of(effective.Design.Links);
            return effective.As(design => design.SystemTemplate);
        }
    }

    /// <summary>
    /// Which fields of a cabecera a template of the drawing may have governed by a variable (I-74 Lote 21, ADR-0066): the ones the template gives.
    /// The depth and the peralte of the post are of each place; a rack has one type of cabecera, so the one of the template does not change; and a
    /// template of «alto de cada poste» has no height of its own. I-74 Lote 25 (ADR-0078): a template with a peralte of its own gives it, so a
    /// variable may govern it.
    /// </summary>
    public static class CabeceraTemplateLinks
    {
        /// <summary>The fields a template never has, whatever its height is.</summary>
        public static IReadOnlyList<PropertyId> OfThePlace { get; } = new[] { CabeceraLinkedProperties.Type, CabeceraLinkedProperties.Depth, CabeceraLinkedProperties.PostPeralte };

        public static bool Takes(DrawingCabeceraTemplate template, PropertyId property)
            => Takes(template.EachPostHeight, property)
               || (property.Equals(CabeceraLinkedProperties.PostPeralte) && DrawingCabeceraTemplates.CanOwnPostPeralte(template) && template.OwnPostPeralte);

        public static bool Takes(bool eachPostHeight, PropertyId property)
            => !OfThePlace.Contains(property) && !(eachPostHeight && property.Equals(CabeceraLinkedProperties.Height));

        /// <summary>The links of a template that has the height of each post: the one of its height goes.</summary>
        public static TemplateLinks For(bool eachPostHeight, TemplateLinks links)
            => links.Without(links.Properties.Where(property => !Takes(eachPostHeight, property)));

        /// <summary>The links a template keeps: the one of its height goes with «alto de cada poste», the one of its peralte with «el de cada rack».</summary>
        public static TemplateLinks For(DrawingCabeceraTemplate template, TemplateLinks links)
            => template == null ? links : links.Without(links.Properties.Where(property => !Takes(template, property)));

        internal static string RefusalText(DrawingCabeceraTemplate template, PropertyId property)
            => (SelectiveLinkedPropertyLabels.Title(property) ?? property.Value) + ": "
               + (property.Equals(CabeceraLinkedProperties.PostPeralte) && DrawingCabeceraTemplates.CanOwnPostPeralte(template)
                   ? PeralteOfEachRackText
                   : OfThePlace.Contains(property) ? "lo da cada rack, no la plantilla, y una variable no lo gobierna." : "la plantilla toma el alto de cada poste y no tiene uno que gobernar.");

        /// <summary>I-74 Lote 25: why the peralte of a template that takes the one of each rack has no variable, and how to give it one.</summary>
        public const string PeralteOfEachRackText = "la plantilla toma el de cada rack y una variable no lo gobierna aquí. Para darle uno con una variable, elige en la plantilla "
            + "«El de la plantilla»; o ponle la variable al peralte del rack.";
    }
}
