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

        public static ProfileCatalogEntry Select(RackCatalog catalog, FrameConstruction construction, string id, double peralte)
        {
            var profiles = For(catalog, construction);
            var requested = profiles.FindProfile(id?.Trim());
            if (requested != null) return requested;

            if (construction == FrameConstruction.StructuralBolted)
            {
                // Early system designs stored the formed id in the same field and selected the CPS by width.
                return profiles.FirstOrDefault(post => Math.Abs(post.Width - peralte) < 1e-6)
                    ?? profiles.FindProfile(catalog?.Defaults?.StructuralPost)
                    ?? profiles.FirstOrDefault();
            }

            return profiles.FindProfile(catalog?.Defaults?.Post) ?? profiles.FirstOrDefault();
        }

        internal static string FormedId(RackCatalog catalog, string id)
            => string.IsNullOrWhiteSpace(id) || For(catalog, FrameConstruction.StructuralBolted).FindProfile(id) != null
                ? catalog?.Defaults?.Post : id;
    }
}
