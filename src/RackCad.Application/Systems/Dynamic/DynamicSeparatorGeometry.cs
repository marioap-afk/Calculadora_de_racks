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
            if (system.HeaderConstruction == FrameConstruction.Formed
                && !system.Modules.Any(module => module.AssociatedFrameConfiguration?.Construction == FrameConstruction.StructuralBolted)
                && !system.HeaderLineOverrides.Any(line => line?.Header?.Construction == FrameConstruction.StructuralBolted))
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
            catch (StructuralSeparatorException ex)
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
            if (system.HeaderConstruction == FrameConstruction.Formed
                && Type(previous) == FrameConstruction.Formed && Type(following) == FrameConstruction.Formed)
            {
                return null;
            }

            var first = At(previous);
            var second = At(following);

            var derivedPost = SystemCabecera.StructuralPost(catalog, system.PostPeralte);
            var firstType = first?.Construction ?? system.HeaderConstruction;
            var secondType = second?.Construction ?? system.HeaderConstruction;
            var firstId = first == null ? derivedPost
                : (Mirrors(system, previous) ? first.LeftPost : first.RightPost)?.PostCatalogId;
            var secondId = second == null ? derivedPost
                : (Mirrors(system, following) ? second.RightPost : second.LeftPost)?.PostCatalogId;

            var result = StructuralSeparator.Resolve(catalog, firstType, firstId, secondType, secondId);
            if (result != null)
            {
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
                length = end - origin;
                if (length <= 0.0)
                {
                    throw new StructuralSeparatorException("El claro del separador es menor que el espacio ocupado por los postes.");
                }
            }
            return result;

            FrameConstruction Type(DynamicRackModule module)
                => (DynamicFrontGeometry.LineOverride(system, module, postIndex) ?? module?.AssociatedFrameConfiguration)?.Construction
                    ?? system.HeaderConstruction;

            RackFrameConfiguration At(DynamicRackModule candidate)
                => candidate?.IsHeader != true ? null
                    : postIndex < 0 ? DynamicFrontGeometry.HeaderConfigurationAt(system, candidate, catalog)
                    : DynamicFrontGeometry.HeaderConfigurationAtPost(system, candidate, catalog, postIndex);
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
