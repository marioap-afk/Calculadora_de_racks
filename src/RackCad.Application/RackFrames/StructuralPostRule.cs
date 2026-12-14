using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// The post of a structural cabecera and the angle its celosía takes with it (I-72): with a post of 4 in the whole celosía is the angle
    /// of 2 in, and when the last post of 4 in goes, the pieces that were that angle go back to the ones of the template of the catalogue.
    /// The editor of cabeceras and the templates of a drawing (I-76) put a post through here.
    /// </summary>
    public static class StructuralPostRule
    {
        private const string BaselinePrefix = "TEMPLATE-";

        public static bool HasFourInchPost(RackFrameConfiguration cabecera)
            => Same(cabecera.LeftPost?.PostCatalogId, StructuralCabeceraIds.FourInchPost)
               || Same(cabecera.RightPost?.PostCatalogId, StructuralCabeceraIds.FourInchPost);

        /// <summary>The celosía follows a post that was just put; <paramref name="hadFourInchPost"/> is how the cabecera was before it.</summary>
        public static void FollowPost(RackFrameConfiguration cabecera, string postId, bool hadFourInchPost, StructuralHeaderTemplate template)
        {
            if (Same(postId, StructuralCabeceraIds.FourInchPost))
                SetBracing(cabecera, StructuralCabeceraIds.TwoInchAngle, StructuralCabeceraIds.TwoInchAngle, null);
            else if (hadFourInchPost && !HasFourInchPost(cabecera) && template != null)
                SetBracing(cabecera, template.HorizontalProfile, template.DiagonalProfile, StructuralCabeceraIds.TwoInchAngle);
        }

        /// <summary>
        /// The two posts of a structural cabecera are <paramref name="postId"/>, with its celosía. Nothing changes when they already are, nor in
        /// a formed cabecera: its post is its own, and its peralte is a parameter.
        /// </summary>
        public static void PutPost(RackFrameConfiguration cabecera, string postId, RackCatalog catalog)
        {
            if (cabecera?.Construction != FrameConstruction.StructuralBolted || IsPost(cabecera, postId)) return;
            var profile = catalog?.StructuralPostProfiles.FindProfile(postId);
            if (profile == null) return;
            var hadFourInchPost = HasFourInchPost(cabecera);
            foreach (var post in new[] { cabecera.LeftPost, cabecera.RightPost }.Where(p => p != null))
            {
                post.PostCatalogId = profile.Id;
                post.Description = string.IsNullOrWhiteSpace(profile.Description) ? profile.Id : profile.Description.Trim();
            }

            FollowPost(cabecera, profile.Id, hadFourInchPost, TemplateOf(cabecera, catalog));
        }

        /// <summary>Whether the two posts of the cabecera are <paramref name="postId"/>.</summary>
        public static bool IsPost(RackFrameConfiguration cabecera, string postId)
            => new[] { cabecera?.LeftPost, cabecera?.RightPost }.All(p => p == null || Same(p.PostCatalogId, postId));

        // The template of the catalogue the cabecera was made from; the first one when it does not name one that is there.
        private static StructuralHeaderTemplate TemplateOf(RackFrameConfiguration cabecera, RackCatalog catalog)
        {
            var baseline = cabecera.StandardBaselineId ?? string.Empty;
            var id = baseline.StartsWith(BaselinePrefix, StringComparison.OrdinalIgnoreCase) ? baseline.Substring(BaselinePrefix.Length) : baseline;
            var templates = catalog.StructuralHeaderTemplates?.Where(t => t != null).ToList();
            return templates?.FirstOrDefault(t => Same(t.Id, id)) ?? templates?.FirstOrDefault();
        }

        private static void SetBracing(RackFrameConfiguration cabecera, string horizontalProfile, string diagonalProfile, string previousProfile)
        {
            foreach (var horizontal in cabecera.Horizontals.Where(h => previousProfile == null || Same(h.ProfileId, previousProfile)))
                horizontal.ProfileId = horizontalProfile;
            foreach (var panel in cabecera.BracingPanels.Where(p => previousProfile == null || Same(p.DiagonalProfileId, previousProfile)))
                panel.DiagonalProfileId = diagonalProfile;
        }

        private static bool Same(string a, string b) => string.Equals((a ?? string.Empty).Trim(), (b ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
