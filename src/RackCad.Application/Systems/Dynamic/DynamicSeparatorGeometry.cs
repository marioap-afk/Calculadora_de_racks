using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>
    /// Resolves the separator elevations of one dynamic lateral section. Drawing and BOM consume the same result so
    /// front-specific post heights cannot change the visible separators without changing their physical quantity.
    /// </summary>
    public static class DynamicSeparatorGeometry
    {
        internal static string BlockReason(DynamicRackSystem system, RackCatalog catalog)
        {
            if (system.HeaderConstruction == FrameConstruction.Formed)
            {
                return null;
            }

            try
            {
                var separators = system.Modules.Where(module => module.Kind == DynamicRackModuleKind.Separator && module.Length > 0.0).ToList();
                for (var post = 0; post <= system.Fronts.Count; post++)
                {
                    if (!DynamicFrontActivation.BoundaryExists(system, post)) continue;
                    var range = DynamicDepthGeometry.CoverageAtPost(system, post);
                    foreach (var module in separators.Where(module => range.Contains(module.Index + 1)))
                    {
                        StructuralAt(system, module, catalog, post, "LATERAL", out _, out _, out _);
                    }
                }
                return null;
            }
            catch (RackOutputBlockedException ex)
            {
                return ex.Message;
            }
        }

        internal static StructuralSeparator StructuralAt(DynamicRackSystem system, DynamicRackModule separator,
            RackCatalog catalog, int postIndex, string view, out double height, out double origin, out double length)
        {
            origin = separator.StartX;
            length = separator.Length;
            var midpoint = 0.5 * (separator.StartX + separator.EndX);
            height = postIndex < 0 ? DynamicFrontGeometry.HeightAt(system, midpoint)
                : DynamicFrontGeometry.PostHeightAt(system, postIndex, midpoint);
            var modules = system.Modules;
            var previous = separator.Index > 0 ? modules[separator.Index - 1] : null;
            var following = separator.Index + 1 < modules.Count ? modules[separator.Index + 1] : null;
            // A rack has ONE cabecera type (I-72 A-8): a formed rack keeps the separator it always had.
            if (system.HeaderConstruction == FrameConstruction.Formed)
            {
                return null;
            }

            var first = At(previous);
            var second = At(following);

            var derivedPost = DynamicFrontGeometry.PostId(system, catalog);
            var firstId = first == null ? derivedPost
                : (Mirrors(system, previous) ? first.LeftPost : first.RightPost)?.PostCatalogId;
            var secondId = second == null ? derivedPost
                : (Mirrors(system, following) ? second.RightPost : second.LeftPost)?.PostCatalogId;

            var result = StructuralSeparator.Resolve(catalog, firstId, secondId);
            var derivedPostHeight = DynamicFrontGeometry.DerivedPostHeightAtPost(system, postIndex, height);
            height = Math.Min(first?.Height ?? derivedPostHeight, second?.Height ?? derivedPostHeight);
            var range = DynamicDepthGeometry.CoverageAtPost(system, postIndex);
            var end = separator.EndX;
            if (previous?.Kind == DynamicRackModuleKind.Separator && (postIndex < 0 || range.Contains(previous.Index + 1)))
            {
                origin = DynamicDerivedPostGeometry.ResolveStructural(catalog, derivedPost,
                    origin, system.DerivedPostReinforced, view).ReinforcementOrigin.X;
            }
            if (following?.Kind == DynamicRackModuleKind.Separator && (postIndex < 0 || range.Contains(following.Index + 1)))
            {
                end = DynamicDerivedPostGeometry.ResolveStructural(catalog, derivedPost,
                    end, system.DerivedPostReinforced, view).PrimaryOrigin.X;
            }
            // The post that closes a Push Back structure stands inside it (DynamicDepthGeometry.ClosingPostSide): the
            // separator meets its face, not the boundary behind it.
            if (DynamicDepthGeometry.ClosingPostSide(system, separator.StartX) == DynamicClosingPostSide.Start)
            {
                origin = DynamicDerivedPostGeometry.ClosingInnerFaceStructural(catalog, derivedPost,
                    separator.StartX, false, system.DerivedPostReinforced, view);
            }
            if (DynamicDepthGeometry.ClosingPostSide(system, separator.EndX) == DynamicClosingPostSide.End)
            {
                end = DynamicDerivedPostGeometry.ClosingInnerFaceStructural(catalog, derivedPost,
                    separator.EndX, true, system.DerivedPostReinforced, view);
            }
            length = end - origin;
            if (length <= 0.0)
            {
                throw new StructuralSeparatorException("El claro del separador es menor que el espacio ocupado por los postes.");
            }
            return result;

            RackFrameConfiguration At(DynamicRackModule candidate)
                => candidate?.IsHeader != true ? null
                    : postIndex < 0 ? DynamicFrontGeometry.HeaderConfigurationAt(system, candidate, catalog)
                    : DynamicFrontGeometry.HeaderConfigurationAtPost(system, candidate, catalog, postIndex);
        }

        /// <summary>
        /// Where a FORMED separator is anchored and its length parameter. Its troquel bolts on the troquel of the post it meets
        /// at each end, <paramref name="troquelX"/> inside that post's face, and its length is the clear span between those two
        /// faces. Between two cabeceras that span is the module, which is all the formed separator ever took. Owner, 2026-12-14,
        /// validating the Push Back two deep: «el separador que va en un poste derivado, tanto el de la izquierda como el de la
        /// derecha, no tienen la longitud correcta para terminar en los troqueles como debería de ser, en dos de fondo es muy
        /// evidente, en estructural funciona correctamente». Next to a reinforced derived post its holes fell on the other
        /// profile, and next to the post that closes the rack at its rear (Push Back, and Dinamico since the same day), outside it.
        /// <para>
        /// The faces are those of the posts as they are drawn (<see cref="DynamicDerivedPostGeometry"/>; FIN_POSTE is one
        /// profile): a cabecera's post stands on the boundary; the post that closes the separator
        /// (<see cref="DynamicDepthGeometry.ClosingPostSide"/>) stands inside it, one profile deep or two when reinforced; a
        /// derived post or the boundary post of a range is drawn from the boundary toward +X, so the separator after it meets
        /// it one profile past the boundary, and the one before it on the boundary, or one profile before it when a reinforced
        /// derived post puts its primary profile there. The structural separator answers the same question with its own pieces
        /// (<see cref="StructuralAt"/>).
        /// </para>
        /// </summary>
        internal static void FormedAt(DynamicRackSystem system, DynamicRackModule separator, RackCatalog catalog, int postIndex,
            double troquelX, out double anchorX, out double length)
        {
            var modules = system.Modules;
            var previous = separator.Index > 0 ? modules[separator.Index - 1] : null;
            var following = separator.Index + 1 < modules.Count ? modules[separator.Index + 1] : null;
            var range = postIndex < 0 ? null : DynamicDepthGeometry.CoverageAtPost(system, postIndex);
            // One profile: where the formed post ends and its reinforcement begins. This is the formed path (the structural
            // separator is StructuralAt), so it asks the formed rules for that point instead of naming it.
            var profile = CatalogLookup.Local(catalog, DynamicFrontGeometry.PostId(system, catalog),
                HeaderConstructionRules.Formed.ReinforcedPostMatePoint, DynamicRackDefaults.IntermediateBeamView).X;
            var closing = system.DerivedPostReinforced ? 2.0 * profile : profile;

            var start = separator.StartX;
            if (DynamicDepthGeometry.ClosingPostSide(system, separator.StartX) == DynamicClosingPostSide.Start) start += closing;
            else if (previous?.IsHeader != true || !InRange(previous)) start += profile;

            var end = separator.EndX;
            if (DynamicDepthGeometry.ClosingPostSide(system, separator.EndX) == DynamicClosingPostSide.End) end -= closing;
            else if (following?.Kind == DynamicRackModuleKind.Separator && InRange(following) && system.DerivedPostReinforced) end -= profile;

            anchorX = start - troquelX;
            length = end - start;

            bool InRange(DynamicRackModule module) => range == null || range.Contains(module.Index + 1);
        }

        internal static bool Mirrors(DynamicRackSystem system, DynamicRackModule module)
            => system.Modules.Take(module.Index).Count(item => item.IsHeader && item.AssociatedFrameConfiguration != null) % 2 == 1;

        public static IReadOnlyList<double> Levels(
            DynamicRackSystem system,
            RackCatalog catalog,
            double height)
        {
            if (system == null || height <= 0.0)
            {
                return Array.Empty<double>();
            }

            var configuration = system.Modules.FirstOrDefault(module => module.IsHeader
                && module.AssociatedFrameConfiguration != null)?.AssociatedFrameConfiguration;
            if (configuration == null)
            {
                return Array.Empty<double>();
            }

            var postId = configuration.LeftPost?.PostCatalogId;
            var troquel = CatalogLookup.Local(
                catalog,
                postId,
                DynamicRackDefaults.SeparatorPostPoint,
                DynamicRackDefaults.IntermediateBeamView);
            var paso = configuration.PasoTroquel > 0.0 ? configuration.PasoTroquel : 2.0;
            return SeparatorLevelCalculator.Levels(
                height,
                troquel.Y,
                paso,
                system.SeparatorCountOverride,
                system.SeparatorSpacingOverride);
        }
    }
}
