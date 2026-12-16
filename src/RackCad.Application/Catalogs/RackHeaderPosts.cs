using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Catalogs
{
    /// <summary>Post selection for rack editors that support both cabecera constructions.</summary>
    public static class RackHeaderPosts
    {
        public static IReadOnlyList<ProfileCatalogEntry> For(RackCatalog catalog, FrameConstruction construction)
            => (construction == FrameConstruction.StructuralBolted ? catalog?.StructuralPostProfiles : catalog?.PostProfiles)
                ?? Array.Empty<ProfileCatalogEntry>();

        /// <summary>
        /// The post of a cabecera of that construction: the one that is named when the catalog has it in the list of the
        /// construction; otherwise the one the rack DERIVES. For a structural cabecera the derived post is the channel
        /// whose width is the peralte asked for — the rule of a post with its own peralte and of a structural cabecera
        /// inside a formed rack, whose «Poste» names an omega — and then the default of the catalog.
        /// <para>
        /// The rack keeps ONE «Poste» for the two constructions (I-72 A-7 leaves that model as A-6 wrote it): an id that
        /// is not in the list is therefore not an error here. An editor that opens a saved rack says when the post it
        /// read was not found (<c>SelectiveDraftEditor</c> load notice).
        /// </para>
        /// </summary>
        public static ProfileCatalogEntry Select(RackCatalog catalog, FrameConstruction construction, string id, double peralte)
        {
            var profiles = For(catalog, construction);
            var requested = profiles.FindProfile(id?.Trim());
            if (requested != null) return requested;

            if (construction == FrameConstruction.StructuralBolted)
            {
                return profiles.FirstOrDefault(post => Math.Abs(post.Width - peralte) < 1e-6)
                    ?? profiles.FindProfile(catalog?.Defaults?.StructuralPost)
                    ?? profiles.FirstOrDefault();
            }

            return profiles.FindProfile(catalog?.Defaults?.Post) ?? profiles.FirstOrDefault();
        }

        /// <summary>The post a new rack of that construction takes, the one a variable of the type gives (I-74 Lote 18); null when there is none.</summary>
        internal static ProfileCatalogEntry Default(RackCatalog catalog, FrameConstruction construction) => Select(catalog, construction, null, double.NaN);

        internal static string FormedId(RackCatalog catalog, string id)
            => string.IsNullOrWhiteSpace(id) || For(catalog, FrameConstruction.StructuralBolted).FindProfile(id) != null
                ? catalog?.Defaults?.Post : id;
    }
}
