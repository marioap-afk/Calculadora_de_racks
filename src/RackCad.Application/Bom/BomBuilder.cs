using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Bom
{
    /// <summary>I-75: a cabecera with how much its left (front) and right (back) post rise above it (a railing post); 0 = none.</summary>
    internal readonly record struct CabeceraPosts(RackFrameConfiguration Cabecera, double LeftExtension, double RightExtension);

    /// <summary>
    /// Aggregates a configuration into a preliminary bill of materials: posts and base plates
    /// from the configuration plus the derived horizontal/diagonal members, grouped by
    /// (category, profile, length) with quantities summed. Pure and unit-testable; no AutoCAD.
    /// </summary>
    public static class BomBuilder
    {
        public const string Post = "Poste";
        public const string Reinforcement = "Refuerzo";
        public const string BasePlate = "Placa base";
        public const string Horizontal = "Horizontal";
        public const string Diagonal = "Diagonal";
        public const string Cabecera = "Cabecera";

        /// <summary>
        /// Groups a set of cabeceras (frames) into BOM COMPONENTS: identical frames (same piece recipe) collapse into one
        /// <see cref="BomComponent"/> whose <see cref="BomComponent.Pieces"/> are that cabecera's pieces and whose
        /// <see cref="BomComponent.Quantity"/> is the count. Used by the selective and dynamic system BOMs so a "cabecera"
        /// shows as one component (not loose posts/plates). Ordered by height.
        /// </summary>
        public static IReadOnlyList<BomComponent> Components(IEnumerable<RackFrameConfiguration> cabeceras, RackCatalog catalog)
            => Components(cabeceras, catalog, allowStructural: false);

        internal static IReadOnlyList<BomComponent> SystemComponents(
            IEnumerable<RackFrameConfiguration> cabeceras, RackCatalog catalog)
            => Components((cabeceras ?? Enumerable.Empty<RackFrameConfiguration>()).Select(c => new CabeceraPosts(c, 0.0, 0.0)), catalog, allowStructural: true);

        /// <summary>
        /// I-75: the same grouping for cabeceras whose front (left) or back (right) post rises above them — the railing post of a
        /// selective mezzanine. A post that rises is counted at its real length; the cabecera keeps its height and recipe, and a
        /// frame with railing posts is a different component from one without. Formed cabeceras only (a structural one ignores it).
        /// </summary>
        internal static IReadOnlyList<BomComponent> SystemComponents(IEnumerable<CabeceraPosts> cabeceras, RackCatalog catalog)
            => Components(cabeceras, catalog, allowStructural: true);

        private static IReadOnlyList<BomComponent> Components(
            IEnumerable<RackFrameConfiguration> cabeceras, RackCatalog catalog, bool allowStructural)
            => Components((cabeceras ?? Enumerable.Empty<RackFrameConfiguration>()).Select(c => new CabeceraPosts(c, 0.0, 0.0)), catalog, allowStructural);

        private static IReadOnlyList<BomComponent> Components(
            IEnumerable<CabeceraPosts> cabeceras, RackCatalog catalog, bool allowStructural)
        {
            var bySignature = new Dictionary<string, BomComponent>(StringComparer.Ordinal);
            var order = new List<string>();

            foreach (var entry in cabeceras ?? Enumerable.Empty<CabeceraPosts>())
            {
                var cabecera = entry.Cabecera;
                if (cabecera == null)
                {
                    continue;
                }

                var structural = allowStructural && cabecera.Construction == FrameConstruction.StructuralBolted;
                var leftRise = structural ? 0.0 : Math.Max(0.0, entry.LeftExtension);
                var rightRise = structural ? 0.0 : Math.Max(0.0, entry.RightExtension);
                var pieces = structural
                    ? StructuralCabeceraBom.Build(RackFrames.SystemCabecera.ResolveStructural(cabecera, catalog), catalog).Lines
                    : Build(cabecera, catalog, leftRise, rightRise).Lines;
                var signature = Signature(pieces);
                if (!bySignature.TryGetValue(signature, out var component))
                {
                    component = new BomComponent
                    {
                        Category = Cabecera,
                        ProfileId = cabecera.LeftPost?.PostCatalogId,
                        Description = DescribeCabecera(cabecera) + DescribeRailing(leftRise, rightRise),
                        Length = Round(cabecera.Height),
                        Quantity = 0,
                        Pieces = pieces
                    };
                    bySignature[signature] = component;
                    order.Add(signature);
                }

                component.Quantity++;
            }

            return order.Select(sig => bySignature[sig]).OrderBy(c => c.Length).ToList();
        }

        private static string Signature(IReadOnlyList<BomLine> pieces)
            => string.Join("|", pieces
                .OrderBy(p => p.Category, StringComparer.Ordinal)
                .ThenBy(p => p.ProfileId, StringComparer.Ordinal)
                .ThenBy(p => p.Length)
                .Select(p => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}~{1}~{2:0.##}~{3}", p.Category, p.ProfileId, p.Length, p.Quantity)));

        private static string DescribeCabecera(RackFrameConfiguration cabecera)
            => string.Format(System.Globalization.CultureInfo.InvariantCulture, "Cabecera {0:0.#}\" · fondo {1:0.#}\"", cabecera.Height, cabecera.Depth);

        // I-75: «· barandal +60" en un poste», «en los dos postes» or «+60" y +30"», so the railing frames read apart from the
        // rest. It does not say which side: a frame with its tall post at the front has the same pieces as one with it at the
        // back (the same frame, turned), and the BOM groups them as one component.
        private static string DescribeRailing(double left, double right)
        {
            if (left <= 0.0 && right <= 0.0) return string.Empty;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            if (left > 0.0 && right > 0.0)
            {
                return Math.Abs(left - right) < 1e-9
                    ? string.Format(c, " · barandal +{0:0.#}\" en los dos postes", left)
                    : string.Format(c, " · barandal +{0:0.#}\" y +{1:0.#}\"", Math.Max(left, right), Math.Min(left, right));
            }

            return string.Format(c, " · barandal +{0:0.#}\" en un poste", Math.Max(left, right));
        }

        public static BillOfMaterials Build(RackFrameConfiguration configuration, RackCatalog catalog)
            => Build(configuration, catalog, 0.0, 0.0);

        /// <summary>
        /// I-75: the pieces of a formed cabecera whose left (front) / right (back) post rises <paramref name="leftExtension"/> /
        /// <paramref name="rightExtension"/> above it: that post is counted at its real length; its reinforcement keeps its own.
        /// </summary>
        internal static BillOfMaterials Build(RackFrameConfiguration configuration, RackCatalog catalog, double leftExtension, double rightExtension)
        {
            RackFrames.FormedCabecera.Require(configuration);

            var raw = new List<RawItem>();

            if (configuration != null)
            {
                AddPost(raw, configuration.LeftPost, configuration.Height, Math.Max(0.0, leftExtension));
                AddPost(raw, configuration.RightPost, configuration.Height, Math.Max(0.0, rightExtension));
                AddPlate(raw, configuration.LeftBasePlate);
                AddPlate(raw, configuration.RightBasePlate);

                foreach (var member in configuration.Members ?? Enumerable.Empty<FrameMember>())
                {
                    var category = CategoryFor(member.MemberType);

                    if (category != null)
                    {
                        raw.Add(new RawItem(category, member.ProfileId, Round(member.Length), Math.Max(1, member.Quantity)));
                    }
                }
            }

            var lines = raw
                .GroupBy(item => (item.Category, Id: Normalize(item.ProfileId), item.Length))
                .Select(group => new BomLine
                {
                    Category = group.Key.Category,
                    ProfileId = group.Key.Id,
                    Length = group.Key.Length,
                    Quantity = group.Sum(item => item.Quantity),
                    Description = ResolveDescription(catalog, group.Key.Category, group.Key.Id)
                })
                .OrderBy(line => CategoryOrder(line.Category))
                .ThenBy(line => line.ProfileId, StringComparer.OrdinalIgnoreCase)
                .ThenBy(line => line.Length)
                .ToList();

            return new BillOfMaterials(lines);
        }

        /// <summary>Merges several bills of materials into one, summing quantities of identical lines.</summary>
        public static BillOfMaterials Merge(IEnumerable<BillOfMaterials> boms)
        {
            var lines = (boms ?? Enumerable.Empty<BillOfMaterials>())
                .Where(bom => bom != null)
                .SelectMany(bom => bom.Lines)
                .GroupBy(line => (line.Category, Id: Normalize(line.ProfileId), line.Length))
                .Select(group => new BomLine
                {
                    Category = group.Key.Category,
                    ProfileId = group.Key.Id,
                    Length = group.Key.Length,
                    Quantity = group.Sum(line => line.Quantity),
                    Description = group.Select(line => line.Description).FirstOrDefault(d => !string.IsNullOrEmpty(d)) ?? string.Empty
                })
                .OrderBy(line => CategoryOrder(line.Category))
                .ThenBy(line => line.ProfileId, StringComparer.OrdinalIgnoreCase)
                .ThenBy(line => line.Length)
                .ToList();

            return new BillOfMaterials(lines);
        }

        private static void AddPost(List<RawItem> raw, PostAssembly post, double height, double extension)
        {
            if (post == null || string.IsNullOrWhiteSpace(post.PostCatalogId))
            {
                return;
            }

            raw.Add(new RawItem(Post, post.PostCatalogId, Round(height + extension), 1));

            if (post.HasReinforcement && !string.IsNullOrWhiteSpace(post.ReinforcementCatalogId))
            {
                // The reinforcement has its own length (its LONGITUD), not the full header height.
                var reinforcementLength = post.ReinforcementHeight > 0.0 ? post.ReinforcementHeight : height;
                raw.Add(new RawItem(Reinforcement, post.ReinforcementCatalogId, Round(reinforcementLength), 1));
            }
        }

        private static void AddPlate(List<RawItem> raw, BasePlatePlacement plate)
        {
            if (plate != null && !string.IsNullOrWhiteSpace(plate.PlateCatalogId))
            {
                raw.Add(new RawItem(BasePlate, plate.PlateCatalogId, 0.0, 1));
            }
        }

        private static string CategoryFor(FrameMemberType type)
        {
            switch (type)
            {
                case FrameMemberType.LowerHorizontal:
                case FrameMemberType.UpperHorizontal:
                case FrameMemberType.IntermediateHorizontal:
                case FrameMemberType.AdditionalHorizontal:
                    return Horizontal;
                case FrameMemberType.DiagonalBrace:
                    return Diagonal;
                default:
                    return null;
            }
        }

        private static string ResolveDescription(RackCatalog catalog, string category, string id)
        {
            if (catalog == null || string.IsNullOrWhiteSpace(id))
            {
                return string.Empty;
            }

            if (category == BasePlate)
            {
                return catalog.BasePlates.FindBasePlate(id)?.Description ?? string.Empty;
            }

            // Reinforcements are posts; horizontals and diagonals are both truss members.
            var list = category == Post || category == Reinforcement ? catalog.PostProfiles
                : category == Horizontal || category == Diagonal ? catalog.TrussProfiles
                : null;

            return list?.FindProfile(id)?.Description ?? string.Empty;
        }

        private static int CategoryOrder(string category)
        {
            switch (category)
            {
                case Post: return 0;
                case Reinforcement: return 1;
                case BasePlate: return 2;
                case Horizontal: return 3;
                case Diagonal: return 4;
                default: return 5;
            }
        }

        private static double Round(double value)
        {
            return Math.Round(value, 2);
        }

        private static string Normalize(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        private readonly struct RawItem
        {
            public RawItem(string category, string profileId, double length, int quantity)
            {
                Category = category;
                ProfileId = profileId;
                Length = length;
                Quantity = quantity;
            }

            public string Category { get; }
            public string ProfileId { get; }
            public double Length { get; }
            public int Quantity { get; }
        }
    }
}
