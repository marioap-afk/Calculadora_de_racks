using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// Builds a <see cref="RackFrameConfiguration"/> from a self-describing template plus the
    /// dimensions (post type, height, depth). The template names every piece (horizontal profiles
    /// and quantities, diagonal profile, brace connection points, base plate, post); empty ids fall
    /// back to <see cref="RackDefaults"/>. No catalog ids or profile rules are hardcoded here, so the
    /// frame is fully defined by the JSON catalogs.
    /// </summary>
    public sealed class RackFrameConfigurationFactory
    {
        /// <summary>
        /// The post ends this many inches above the TOP celosía horizontal (the "remate"). So the total height is
        /// <c>topHorizontal + PostTopRemate</c>: the elevations are computed so the top horizontal lands exactly at
        /// <c>height - PostTopRemate</c>, which makes the built height equal the requested height (240 in → 240 in,
        /// not 242). Shared with the configurator VM so both agree on what "height" means.
        /// </summary>
        public const double PostTopRemate = 4.0;

        /// <summary>Largest leftover (in) above the last standard travesaño that a SINGLE closing travesaño
        /// covers; a bigger gap takes two closings so no panel exceeds a safe unbraced clear.</summary>
        internal const double SingleClosingMaxGap = 24.0;

        private readonly RackCatalog catalog;

        public RackFrameConfigurationFactory()
            : this(LoadDefaultCatalog())
        {
        }

        public RackFrameConfigurationFactory(RackCatalog catalog)
        {
            this.catalog = catalog ?? new RackCatalog();
        }

        public RackFrameConfiguration Build(RackFrameTemplate template, string postCatalogId, double height, double depth)
            => Build(template, postCatalogId, height, depth, null);

        internal RackFrameConfiguration Build(RackFrameTemplate template, string postCatalogId, double height, double depth, double? panelClear)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            var horizontals = template.Horizontals;

            // Only the first horizontal's PROFILE is consumed (elevations are computed parametrically below),
            // so the template just needs at least one horizontal — its elevations are no longer validated.
            if (horizontals == null || horizontals.Count < 1)
            {
                throw new ArgumentException("La plantilla debe tener al menos una horizontal (para el perfil).", nameof(template));
            }

            if (height <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), "El alto debe ser mayor que cero.");
            }

            if (depth <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(depth), "El fondo debe ser mayor que cero.");
            }

            var defaults = catalog.Defaults ?? new RackDefaults();
            var postId = FirstNonEmpty(postCatalogId, template.Post, defaults.Post);
            var plateId = FirstNonEmpty(template.BasePlate, defaults.BasePlate);
            var diagonalId = FirstNonEmpty(template.DiagonalProfile, defaults.DiagonalProfile);
            var braceStartId = FirstNonEmpty(template.BraceStartConnectionPoint, defaults.BraceStartConnectionPoint);
            var braceEndId = FirstNonEmpty(template.BraceEndConnectionPoint, defaults.BraceEndConnectionPoint);
            var basePlate = catalog.BasePlates.FindBasePlate(plateId);
            // The plate's mate-to-post anchor now comes from the connection-layout table (a plate can
            // declare several points per view); fall back to the global default.
            var plateConnectionId = FirstNonEmpty(catalog.MountConnectionPointId(plateId), defaults.BasePlateConnectionPoint);

            var configuration = new RackFrameConfiguration
            {
                Name = template.Name,
                Units = "in",
                Height = height,
                Depth = depth,
                StandardBaselineId = "TEMPLATE-" + (template.Id ?? "CUSTOM"),
                StandardBaselineVersion = "0.1",
                LeftPost = CreatePost(PostSide.Left, postId),
                RightPost = CreatePost(PostSide.Right, postId),
                LeftBasePlate = CreateBasePlate(PostSide.Left, plateId, basePlate, plateConnectionId),
                RightBasePlate = CreateBasePlate(PostSide.Right, plateId, basePlate, plateConnectionId)
            };

            if (panelClear.HasValue) configuration.PanelClear = panelClear.Value;

            // Parametric standard model: the first travesaño sits at the celosía troquel, then panels of
            // PanelClear, then 0/1/2 closing travesaños that absorb the leftover while clearing the post top.
            // Closing panels carry no diagonal. The shape no longer comes from the template's elevations (it
            // is computed), but the template still supplies the profiles, plate, post and connection points.
            var horizontalProfileId = FirstNonEmpty(horizontals[0].Profile, defaults.HorizontalProfile, diagonalId);
            var elevations = ComputeStandardElevations(
                height, configuration.CelosiaStartTroquel, configuration.PasoTroquel, configuration.PanelClear, PostTopRemate, out var standardCount);

            for (var index = 0; index < elevations.Count; index++)
            {
                AddHorizontal(configuration, index + 1, elevations[index], horizontalProfileId, quantity: 1);
            }

            for (var index = 0; index < elevations.Count - 1; index++)
            {
                var lowerId = "H" + (index + 1).ToString(CultureInfo.InvariantCulture);
                var upperId = "H" + (index + 2).ToString(CultureInfo.InvariantCulture);
                // Standard panels get the template's diagonal; the closing panels above them carry none.
                var arrangement = index < standardCount - 1 ? template.DefaultArrangement : BracingPattern.NoBracing;
                AddPanel(configuration, index + 1, lowerId, upperId, arrangement, diagonalId, braceStartId, braceEndId);
            }

            return configuration;
        }

        /// <summary>
        /// Standard celosía elevations: the first travesaño at the start troquel, then one every
        /// <paramref name="claro"/> up to the top target, then 0/1/2 closing travesaños that land the TOP horizontal
        /// exactly at <c>height - <paramref name="remate"/></c>. <paramref name="standardCount"/> is the number of
        /// evenly-spaced travesaños before the closings (the panels among them carry diagonals). Landing the top at
        /// <c>height - remate</c> makes the built height equal the requested one (post = top horizontal + remate).
        /// </summary>
        private static IReadOnlyList<double> ComputeStandardElevations(
            double height, int troquelStart, double paso, double claro, double remate, out int standardCount)
        {
            if (paso <= 0.0) paso = 2.0;
            if (claro <= 0.0) claro = 44.0;
            if (troquelStart < 1) troquelStart = 1;
            if (remate < 0.0) remate = 0.0;

            return ComputeFormedElevations(height, (troquelStart - 1) * paso, paso, claro, remate, out standardCount);
        }

        internal static IReadOnlyList<double> ComputeFormedElevations(
            double height, double yFirst, double paso, double claro, double remate, out int standardCount)
        {
            if (paso <= 0.0) paso = 2.0;
            // The top horizontal sits `remate` below the post top, so target it there; then the built height = the
            // requested height (top + remate) instead of drifting a troquel above it.
            var topTarget = height - remate;
            var elevations = new List<double>();

            if (topTarget <= yFirst)
            {
                standardCount = 1;
                elevations.Add(yFirst < height ? Math.Round(yFirst, 4) : 0.0);
                return elevations;
            }

            standardCount = (int)Math.Floor((topTarget - yFirst) / claro) + 1;

            for (var index = 0; index < standardCount; index++)
            {
                elevations.Add(Math.Round(yFirst + index * claro, 4));
            }

            var lastStandard = yFirst + (standardCount - 1) * claro;
            var gap = topTarget - lastStandard; // in [0, claro): the distance still to reach the top target

            if (gap <= 1e-4)
            {
                // The last standard IS the top target (a "perfect" height); no closing needed.
                return elevations;
            }

            if (gap <= SingleClosingMaxGap)
            {
                // One closing travesaño AT the top target.
                elevations.Add(Math.Round(topTarget, 4));
            }
            else
            {
                // Two closings: a middle one on an even troquel, then the top target.
                var middle = lastStandard + Math.Floor(gap / 2.0 / paso) * paso;
                if (middle <= lastStandard + 1e-4) middle = lastStandard + paso;
                if (middle >= topTarget - 1e-4) middle = topTarget - paso;
                elevations.Add(Math.Round(middle, 4));
                elevations.Add(Math.Round(topTarget, 4));
            }

            return elevations;
        }

        // ---- Structural bolted cabecera (ADR-0053; Proposal I-72 §3.6, A-5) --------------------------------------

        /// <summary>The closing lattice plate keeps its upper edge this far (in) below the post top.</summary>
        public const double StructuralClosingClearance = 1.0;

        /// <summary>An intermediate lattice plate lands on a multiple of this (in).</summary>
        private const double StructuralIntermediateStep = 2.0;

        /// <summary>
        /// Standard elevations of the lattice plates of a STRUCTURAL BOLTED cabecera. An elevation is the LOWER edge of
        /// its plate. It is NOT <see cref="ComputeStandardElevations"/> with other numbers — it has two targets (fit
        /// entirely, and close one inch below the top) and a no-overlap rule:
        /// <list type="number">
        ///   <item>no plate rises above the post; flush with the top is allowed;</item>
        ///   <item>the array: the first plate at <paramref name="startElevation"/>, then one every
        ///   <paramref name="panelClear"/> while it fits entirely;</item>
        ///   <item>the closing: one more plate with its upper edge <see cref="StructuralClosingClearance"/> below the
        ///   top, only if it lands above the last of the array;</item>
        ///   <item>no overlap: with less than a plate height between the last of the array and the closing, there is
        ///   no closing;</item>
        ///   <item>the intermediate: with more than <see cref="SingleClosingMaxGap"/> between them, one plate at half
        ///   that span, rounded DOWN to a multiple of two inches.</item>
        /// </list>
        /// Returns false, with its reason, when not even the first plate fits. <paramref name="arrayCount"/> is how many
        /// of the leading elevations belong to the array: the panels among them carry the diagonal, the closing panels
        /// above them do not.
        /// </summary>
        public static bool TryComputeStructuralElevations(
            double postHeight, double plateHeight, double startElevation, double panelClear,
            out IReadOnlyList<double> elevations, out int arrayCount, out string reason)
        {
            var result = new List<double>();
            elevations = result;
            arrayCount = 0;
            reason = null;

            if (postHeight <= 0.0 || plateHeight <= 0.0 || panelClear <= 0.0 || startElevation < 0.0)
            {
                reason = "El alto del poste, el alto de la placa de celosía y el claro entre placas deben ser mayores que cero.";
                return false;
            }

            const double tolerance = 1e-6;

            if (startElevation + plateHeight > postHeight + tolerance)
            {
                reason = string.Format(
                    CultureInfo.InvariantCulture,
                    "La primera placa de celosía no cabe en el poste: empieza en {0:0.###} in, mide {1:0.###} in y el poste mide {2:0.###} in.",
                    startElevation, plateHeight, postHeight);
                return false;
            }

            for (var elevation = startElevation; elevation + plateHeight <= postHeight + tolerance; elevation += panelClear)
            {
                result.Add(Math.Round(elevation, 4));
            }

            arrayCount = result.Count;
            var last = result[result.Count - 1];
            var closing = postHeight - plateHeight - StructuralClosingClearance;
            var gap = closing - last;

            if (gap < plateHeight - tolerance)
            {
                // The closing would not clear the last plate of the array (or would not even be above it).
                return true;
            }

            if (gap > SingleClosingMaxGap + tolerance)
            {
                var half = Math.Floor(gap / 2.0 / StructuralIntermediateStep + tolerance) * StructuralIntermediateStep;
                result.Add(Math.Round(last + half, 4));
            }

            result.Add(Math.Round(closing, 4));
            return true;
        }

        /// <summary>
        /// Builds a structural cabecera using the default post profile.
        /// </summary>
        public bool TryBuildStructural(
            StructuralHeaderTemplate template, double height, double depth,
            out RackFrameConfiguration configuration, out string reason)
            => TryBuildStructural(template, height, depth, out configuration, out reason, leftPostId: null);

        /// <summary>
        /// Builds a structural cabecera from the template, dimensions and selected posts.
        /// The structural default is used when no left post is supplied. The right post inherits the left
        /// when omitted. Explicit selections and the pieces of the template must resolve in the structural catalog.
        /// </summary>
        public bool TryBuildStructural(
            StructuralHeaderTemplate template, double height, double depth,
            out RackFrameConfiguration configuration, out string reason,
            string leftPostId, string rightPostId = null, double? panelClear = null)
        {
            configuration = null;
            reason = null;

            if (template == null)
            {
                reason = "No hay plantilla de cabecera estructural.";
                return false;
            }

            if (height <= 0.0 || depth <= 0.0)
            {
                reason = "El alto y el fondo deben ser mayores que cero.";
                return false;
            }

            var defaults = catalog.Defaults ?? new RackDefaults();
            var leftId = FirstNonEmpty(leftPostId, defaults.StructuralPost);
            var rightId = FirstNonEmpty(rightPostId, leftId);
            var leftPost = catalog.StructuralPostProfiles.FindProfile(leftId);
            var rightPost = catalog.StructuralPostProfiles.FindProfile(rightId);
            if (leftPost == null || rightPost == null)
            {
                reason = "El poste '" + (leftPost == null ? leftId : rightId) + "' no está en el catálogo estructural.";
                return false;
            }

            var plate = catalog.StructuralBasePlates.FindBasePlate(template.BasePlate);
            var latticePlate = catalog.LatticePlates.FindLatticePlate(template.LatticePlate);
            var horizontal = catalog.StructuralTrussProfiles.FindProfile(template.HorizontalProfile);
            var diagonal = catalog.StructuralTrussProfiles.FindProfile(template.DiagonalProfile);

            if (plate == null || latticePlate == null || horizontal == null || diagonal == null)
            {
                reason = "La plantilla estructural '" + (template.Name ?? template.Id) + "' nombra una pieza que no está en el catálogo estructural: "
                    + string.Join(", ", new[]
                    {
                        plate == null ? "placa base" : null,
                        latticePlate == null ? "placa de celosía" : null,
                        horizontal == null ? "travesaño" : null,
                        diagonal == null ? "diagonal" : null
                    }.Where(piece => piece != null)) + ".";
                return false;
            }

            if (!template.CelosiaStartElevation.HasValue)
            {
                reason = "La plantilla estructural '" + (template.Name ?? template.Id) + "' no dice dónde empieza la celosía.";
                return false;
            }

            if (template.DefaultArrangement != BracingPattern.NoBracing && template.DefaultArrangement != BracingPattern.SingleDiagonal)
            {
                reason = "La cabecera estructural solo admite «Sin celosía» o «Diagonal simple».";
                return false;
            }

            if (string.Equals(leftPost.Id, StructuralCabeceraIds.FourInchPost, StringComparison.OrdinalIgnoreCase)
                || string.Equals(rightPost.Id, StructuralCabeceraIds.FourInchPost, StringComparison.OrdinalIgnoreCase))
            {
                var angle = catalog.StructuralTrussProfiles.FindProfile(StructuralCabeceraIds.TwoInchAngle);
                if (angle == null)
                {
                    reason = "La celosía de 2 in del poste de 4 in no está en el catálogo estructural.";
                    return false;
                }

                horizontal = angle;
                diagonal = angle;
            }

            var frame = new RackFrameConfiguration
            {
                Name = template.Name,
                Units = "in",
                Height = height,
                Depth = depth,
                Construction = FrameConstruction.StructuralBolted,
                CelosiaStartElevation = template.CelosiaStartElevation,
                StandardBaselineId = "TEMPLATE-" + (template.Id ?? "CUSTOM"),
                StandardBaselineVersion = "0.1"
            };

            if (panelClear.HasValue)
            {
                if (!double.IsFinite(panelClear.Value) || panelClear.Value < latticePlate.Height)
                {
                    reason = "El claro general debe ser al menos el alto de la placa de celosía.";
                    return false;
                }

                frame.PanelClear = panelClear.Value;
            }

            if (!TryComputeStructuralElevations(
                    height, latticePlate.Height, template.CelosiaStartElevation.Value, frame.PanelClear,
                    out var elevations, out var arrayCount, out reason))
            {
                return false;
            }

            var mount = FirstNonEmpty(catalog.MountConnectionPointId(plate.Id), StructuralCabeceraIds.BasePlateMount);
            frame.LeftPost = CreateStructuralPost(PostSide.Left, leftPost, latticePlate.Id);
            frame.RightPost = CreateStructuralPost(PostSide.Right, rightPost, latticePlate.Id);
            frame.LeftBasePlate = CreateStructuralBasePlate(PostSide.Left, plate, mount);
            frame.RightBasePlate = CreateStructuralBasePlate(PostSide.Right, plate, mount);

            for (var index = 0; index < elevations.Count; index++)
            {
                AddHorizontal(frame, index + 1, elevations[index], horizontal.Id, quantity: 1);
            }

            for (var index = 0; index < elevations.Count - 1; index++)
            {
                var lowerId = "H" + (index + 1).ToString(CultureInfo.InvariantCulture);
                var upperId = "H" + (index + 2).ToString(CultureInfo.InvariantCulture);
                var arrangement = index < arrayCount - 1 ? template.DefaultArrangement : BracingPattern.NoBracing;
                AddPanel(frame, index + 1, lowerId, upperId, arrangement, diagonal.Id,
                    StructuralCabeceraIds.DiagonalStartPoint, StructuralCabeceraIds.DiagonalEndPoint);
                // Standard of the Owner: travesaños on side A (AddHorizontal's Front), diagonals on side B.
                frame.BracingPanels[frame.BracingPanels.Count - 1].MountingFace = FrameSide.Back;
            }

            configuration = frame;
            return true;
        }

        /// <summary>The description comes from the plate's own row; the formed fallback text names a bolted plate.</summary>
        private static BasePlatePlacement CreateStructuralBasePlate(PostSide side, BasePlateCatalogEntry plate, string connectionPointId)
        {
            return new BasePlatePlacement
            {
                PostSide = side,
                PlateCatalogId = plate.Id,
                Description = NormalizeOrFallback(plate.Description, plate.Label),
                ConnectionPointId = connectionPointId
            };
        }

        private static PostAssembly CreateStructuralPost(PostSide side, ProfileCatalogEntry profile, string latticePlateId)
        {
            return new PostAssembly
            {
                Side = side,
                PostCatalogId = profile.Id,
                Description = NormalizeOrFallback(profile.Description, profile.Id),
                HasReinforcement = false,
                LatticePlateCatalogId = latticePlateId
            };
        }

        private PostAssembly CreatePost(PostSide side, string postCatalogId)
        {
            var profile = catalog.PostProfiles.FindProfile(postCatalogId);

            return new PostAssembly
            {
                Side = side,
                PostCatalogId = postCatalogId,
                Description = NormalizeOrFallback(profile?.Description, postCatalogId),
                HasReinforcement = false
            };
        }

        private static BasePlatePlacement CreateBasePlate(PostSide side, string plateCatalogId, BasePlateCatalogEntry plate, string connectionPointId)
        {
            return new BasePlatePlacement
            {
                PostSide = side,
                PlateCatalogId = plateCatalogId,
                Description = NormalizeOrFallback(plate?.Description, "Placa base atornillable"),
                ConnectionPointId = connectionPointId
            };
        }

        private static void AddHorizontal(RackFrameConfiguration configuration, int number, double elevation, string profileId, int quantity)
        {
            configuration.Horizontals.Add(new FrameHorizontal
            {
                Id = "H" + number.ToString(CultureInfo.InvariantCulture),
                Number = number,
                Elevation = elevation,
                ProfileId = profileId,
                Quantity = quantity,
                MountingFace = FrameSide.Front,
                State = FrameComponentState.Standard,
                IsStandard = true
            });
        }

        private static void AddPanel(
            RackFrameConfiguration configuration,
            int number,
            string lowerHorizontalId,
            string upperHorizontalId,
            BracingPattern arrangement,
            string diagonalProfileId,
            string braceStartConnectionPointId,
            string braceEndConnectionPointId)
        {
            configuration.BracingPanels.Add(new BracingPanel
            {
                PanelId = "P" + number.ToString(CultureInfo.InvariantCulture),
                Number = number,
                LowerHorizontalId = lowerHorizontalId,
                UpperHorizontalId = upperHorizontalId,
                Arrangement = arrangement,
                MountingFace = FrameSide.Front,
                DiagonalProfileId = diagonalProfileId,
                DiagonalDirection = DiagonalDirection.AutoAlternating,
                StartConnectionPointId = braceStartConnectionPointId,
                EndConnectionPointId = braceEndConnectionPointId,
                IsStandard = true,
                IsException = false
            });
        }

        private static RackCatalog LoadDefaultCatalog()
        {
            try
            {
                return JsonRackCatalogProvider.FromBaseDirectory().Load();
            }
            catch
            {
                return new RackCatalog();
            }
        }

        private static string FirstNonEmpty(params string[] candidates)
        {
            foreach (var candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(candidate))
                {
                    return candidate.Trim();
                }
            }

            return string.Empty;
        }

        private static string NormalizeText(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        private static string NormalizeOrFallback(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}
