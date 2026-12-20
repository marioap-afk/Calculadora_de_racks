using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 11): the posts a tower can have, the ones of the catalog for its type of header. One that is added to <c>secciones.csv</c> is here by
    /// itself, and with it its troquel (<see cref="RackTroqueles"/>), which decides the largueros of the floors of the aisles.
    /// </summary>
    public static class PickTowerPosts
    {
        public static IReadOnlyList<ProfileCatalogEntry> For(PickTowerRack rack, RackCatalog catalog) => RackHeaderPosts.For(catalog, rack.Construction);

        /// <summary>The post written in the tower, as the catalog has it; null when it has the one of its type, or its cabecera template gives it.</summary>
        internal static ProfileCatalogEntry ChosenOf(PickTowerRack rack, RackCatalog catalog) =>
            string.IsNullOrWhiteSpace(rack.PostId) || IsGiven(rack) ? null : For(rack, catalog).FindProfile(rack.PostId.Trim());

        /// <summary>The width a structural post has when none is chosen: the channel the tower had before Lote 11.</summary>
        internal const double StructuralWidth = 4.0;

        /// <summary>The post the headers of the tower have: the one of its template, the one chosen or the one of their type; null when the catalog has none.</summary>
        public static ProfileCatalogEntry Of(PickTowerRack rack, RackCatalog catalog) =>
            RackHeaderPosts.Select(catalog, rack.Construction, RackCabeceraTemplateChoice.PostOf(PickTowerCabeceraTemplate.Of(rack), rack.PostId), StructuralWidth);

        /// <summary>
        /// The tower without the largueros chosen for its floors that do not go on the troquel of its post: they go back to «Automático». It is what the page
        /// does when the post changes by hand; a tower that is read, or that a variable changes, says it and is not produced.
        /// </summary>
        public static PickTowerRack WithBeamsThatGo(PickTowerRack rack, RackCatalog catalog)
        {
            var troquel = RackTroqueles.OfPost(catalog, Of(rack, catalog)?.Id);
            string Goes(string beam) => string.IsNullOrWhiteSpace(beam) || RackTroqueles.Goes(catalog, beam, troquel) ? beam : null;
            var floors = rack.Floors with { EdgeBeamId = Goes(rack.Floors.EdgeBeamId), InnerBeamId = Goes(rack.Floors.InnerBeamId) };
            return floors.Equals(rack.Floors) ? rack : rack with { Floors = floors };
        }

        /// <summary>Whether the cabecera template of the tower gives its post.</summary>
        public static bool IsGiven(PickTowerRack rack) => RackCabeceraTemplateChoice.GivesPost(PickTowerCabeceraTemplate.Of(rack));

        /// <summary>Why the post written in the tower cannot be used; null when it can, or when there is none.</summary>
        public static string Refusal(PickTowerRack rack, RackCatalog catalog) =>
            string.IsNullOrWhiteSpace(rack.PostId) || IsGiven(rack) || ChosenOf(rack, catalog) != null ? null
                : "El poste «" + rack.PostId + "» no está en el catálogo para una cabecera " + (HeaderConstructionRules.For(rack.Construction).IsStructural ? "estructural" : "formada")
                  + ": elige otro en «Poste».";
    }
}
