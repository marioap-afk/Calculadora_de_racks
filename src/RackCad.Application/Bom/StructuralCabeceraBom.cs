using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;

namespace RackCad.Application.Bom
{
    /// <summary>
    /// The bill of materials of a structural bolted cabecera, read off its RESOLVED model (ADR-0053; Proposal I-72
    /// §3.8). It counts physical pieces, not drawn instances: a member on both sides of the plate is two pieces, and a
    /// member is counted by its CUT length — the same two holes the drawing stretches the block between, plus the
    /// profile's end allowance at both ends. Bolts carry no catalog data and stay out.
    /// <see cref="BomBuilder.Build"/> is the bill of the FORMED cabecera and refuses a structural one.
    /// </summary>
    public static class StructuralCabeceraBom
    {
        public const string LatticePlate = "Placa de celosía";

        public static BillOfMaterials Build(StructuralCabeceraModel model, RackCatalog catalog)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var raw = new List<(string Category, string Id, double Length, int Quantity)>();

            foreach (var post in model.Posts)
            {
                raw.Add((BomBuilder.Post, post.PostId, Round(model.Height), 1));
                raw.Add((BomBuilder.BasePlate, post.BasePlateId, 0.0, 1));

                if (!string.IsNullOrWhiteSpace(post.ReinforcementId) && post.ReinforcementHeight > 0.0)
                {
                    raw.Add((BomBuilder.Reinforcement, post.ReinforcementId, Round(post.ReinforcementHeight), 1));
                }
            }

            foreach (var plate in model.Plates)
            {
                raw.Add((LatticePlate, plate.PieceId, 0.0, 1));
            }

            foreach (var member in model.Members)
            {
                raw.Add((
                    member.Kind == StructuralMemberKind.Travesano ? BomBuilder.Horizontal : BomBuilder.Diagonal,
                    member.PieceId,
                    Round(member.CutLength),
                    member.PhysicalCount));
            }

            var lines = raw
                .GroupBy(item => (item.Category, Id: (item.Id ?? string.Empty).Trim(), item.Length))
                .Select(group => new BomLine
                {
                    Category = group.Key.Category,
                    ProfileId = group.Key.Id,
                    Length = group.Key.Length,
                    Quantity = group.Sum(item => item.Quantity),
                    Description = Describe(catalog, group.Key.Category, group.Key.Id)
                })
                .OrderBy(line => Order(line.Category))
                .ThenBy(line => line.ProfileId, StringComparer.OrdinalIgnoreCase)
                .ThenBy(line => line.Length)
                .ToList();

            return new BillOfMaterials(lines);
        }

        private static string Describe(RackCatalog catalog, string category, string id)
        {
            if (catalog == null || string.IsNullOrWhiteSpace(id))
            {
                return string.Empty;
            }

            switch (category)
            {
                case BomBuilder.Post:
                case BomBuilder.Reinforcement:
                    return catalog.StructuralPostProfiles.FindProfile(id)?.Description ?? string.Empty;
                case BomBuilder.BasePlate:
                    var plate = catalog.StructuralBasePlates.FindBasePlate(id);
                    return plate == null ? string.Empty : FirstNonEmpty(plate.Description, plate.DisplayName);
                case LatticePlate:
                    var latticePlate = catalog.LatticePlates.FindLatticePlate(id);
                    return latticePlate == null ? string.Empty : FirstNonEmpty(latticePlate.Description, latticePlate.DisplayName);
                default:
                    return catalog.StructuralTrussProfiles.FindProfile(id)?.Description ?? string.Empty;
            }
        }

        private static int Order(string category)
        {
            switch (category)
            {
                case BomBuilder.Post: return 0;
                case BomBuilder.Reinforcement: return 1;
                case BomBuilder.BasePlate: return 2;
                case LatticePlate: return 3;
                case BomBuilder.Horizontal: return 4;
                case BomBuilder.Diagonal: return 5;
                default: return 6;
            }
        }

        private static double Round(double value) => Math.Round(value, 2);

        private static string FirstNonEmpty(params string[] candidates)
            => candidates.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate)) ?? string.Empty;
    }
}
