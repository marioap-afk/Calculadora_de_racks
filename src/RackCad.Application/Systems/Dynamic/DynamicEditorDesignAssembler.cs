using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>
    /// The dynamic editor's recompute core, extracted from the window (I-21): it decides when a full rebuild is needed,
    /// updates calculated cabecera heights in place, and assembles the persisted <see cref="DynamicRackDesign"/> from the
    /// resolved system, the editable <see cref="DynamicFrontMatrix"/> and the scalar inputs. It composes the existing
    /// builder/resolver instead of duplicating their geometry. The window keeps only WPF: reading fields, choosing the header
    /// height, and drawing.
    /// <para>
    /// A rebuild itself, and what the user's customizations become across it, is <see cref="DynamicRackRebuild"/> (I-53,
    /// OD-2.b): the ordinal pair that carried only the per-header fondos was retired by I-53D.
    /// </para>
    /// </summary>
    public sealed class DynamicEditorDesignAssembler
    {
        private readonly DynamicRackSystemBuilder builder;
        private readonly DynamicRackSystemResolver resolver;
        private readonly RackFrameConfigurationFactory factory;

        public DynamicEditorDesignAssembler(
            RackCatalog catalog,
            DynamicRackSystemBuilder builder,
            DynamicRackSystemResolver resolver)
        {
            this.builder = builder ?? throw new ArgumentNullException(nameof(builder));
            this.resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            factory = new RackFrameConfigurationFactory(catalog);
        }

        /// <summary>
        /// Whether the module SEQUENCE must be rebuilt from scratch: only a pallet change or a change in the number of
        /// fondos does that. Height-only inputs update in place so per-module edits survive. (The window ORs this with its
        /// explicit "restaurar estándar" flag.)
        /// </summary>
        public static bool MustRebuild(DynamicRackSystem system, PalletSpecification pallet, DynamicDepthLayout depthLayout)
            => system == null
               || system.Modules.Count == 0
               || !SamePallet(system.Pallet, pallet)
               || !DynamicDepthGeometry.Matches(system, depthLayout);

        /// <summary>Two depths of pallet closer than this are the same one: the rack keeps the one it has.</summary>
        internal const double SameDepth = 1e-6;

        private static bool SamePallet(PalletSpecification a, PalletSpecification b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            return Math.Abs(a.Front - b.Front) < 1e-6
                && Math.Abs(a.Depth - b.Depth) < SameDepth
                && Math.Abs(a.Height - b.Height) < 1e-6
                && Math.Abs(a.Weight - b.Weight) < 1e-6;
        }

        /// <summary>Update calculated cabeceras on the EXISTING modules to a new height. Custom cabeceras remain untouched,
        /// matching the selective editor's contract: calculated inputs may regenerate defaults but never overwrite edits.</summary>
        public void UpdateHeaderHeightInPlace(DynamicRackSystem system, double newHeight, string postId)
        {
            if (system == null)
            {
                return;
            }

            foreach (var module in system.Modules)
            {
                if (!module.IsHeader || !module.UseCalculatedHeaderConfiguration)
                {
                    continue;
                }

                var fondo = module.Length > 0.0 ? module.Length : system.DefaultHeaderLength;
                module.AssociatedFrameConfiguration = factory.Build(RackFrameTemplateCatalog.Default, postId, newHeight, fondo);
            }

            builder.Refresh(system);
        }

        /// <summary>
        /// Assemble the persisted design from the resolved system, the editable fronts and the scalar inputs (was the
        /// snapshot+fill block of Recompose). The result owns independent header configurations and can be resolved again.
        /// </summary>
        public DynamicRackDesign BuildDesign(
            DynamicRackSystem system,
            DynamicFrontMatrix matrix,
            int levels,
            double firstLevel,
            double beamDepth,
            string headerPostCatalogId,
            int palletsDeep,
            double postPeralte,
            double palletTolerance,
            DynamicAnnotationOptions annotations,
            IEnumerable<SelectiveSafetySelection> safetySelections)
        {
            var design = resolver.Snapshot(system, levels, firstLevel, beamDepth, headerPostCatalogId);
            design.PalletsDeep = palletsDeep;
            design.PostPeralte = postPeralte;
            design.PalletTolerance = palletTolerance;
            design.IntermediateBeamDepths.Clear();
            design.Fronts.Clear();
            foreach (var frontDesign in matrix.BuildFrontDesigns())
            {
                design.Fronts.Add(frontDesign);
            }

            var options = annotations ?? new DynamicAnnotationOptions();
            design.NumberFronts = options.NumberFronts;
            design.NumberLevels = options.NumberLevels;
            design.DrawRackName = options.DrawRackName;
            design.AnnotationScale = options.AnnotationScale > 0.0 ? options.AnnotationScale : 1.0;
            design.Dimensions = options.Dimensions;
            design.DimensionViews = options.DimensionViews; // I-50 C-09: las opciones mandan tras el snapshot, tal cual
            design.DimensionStyle = options.DimensionStyle;
            DynamicEditorSafety.CopyDrawable(design.SafetySelections, safetySelections);
            return design;
        }
    }
}
