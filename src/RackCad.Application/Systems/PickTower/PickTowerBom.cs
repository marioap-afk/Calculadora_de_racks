using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the BOM of a tower, with the components the BOM of RackCad already has. The headers, the separators and the loose
    /// posts are counted line of posts by line of posts, each with the height it is drawn with; the beams and the beds come from the BOM of the
    /// Dinámico and of the Push Back, one bed at a time; the safety elements (Lote 9) are the pieces the
    /// views draw. The tunnel beams are not drawn and not counted. Pallets never are.
    /// </summary>
    public static class PickTowerBom
    {
        // What the BOM of a bed adds to the one of the tower: the rest of it is the structure, counted apart.
        private static readonly HashSet<string> BedCategories = new HashSet<string>(StringComparer.Ordinal)
        {
            SystemBomBuilder.InOutBeam, SystemBomBuilder.IntermediateBeam, SystemBomBuilder.Cama, PushBackBomBuilder.HighEndBeam, PushBackBomBuilder.RearTope,
            SelectiveBomBuilder.Safety, // its entrance guides
        };

        /// <summary>The BOM of a tower; one with errors throws <see cref="ArgumentException"/>, as it has no views either.</summary>
        public static BillOfMaterials Build(PickTowerRack rack, RackCatalog catalog)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            if (!PickTowerRules.IsValid(rack)) throw new ArgumentException("La torre tiene errores: no se cuenta.", nameof(rack));
            return Build(new PickTowerPlans(rack, catalog));
        }

        internal static BillOfMaterials Build(PickTowerPlans plans) =>
            new BillOfMaterials(Merged(Structure(plans).Concat(Beds(plans)).Concat(Safety(plans))));

        /// <summary>The heads of the table of the pieces of the structure.</summary>
        internal static IReadOnlyList<string> Heads { get; } = new[] { "Pieza", "Descripción", "Medida", "Cantidad" };

        internal static IReadOnlyList<IReadOnlyList<string>> StructureRows(PickTowerPlans plans) => Merged(Structure(plans).Concat(Safety(plans))
                .Concat(Beds(plans).Where(component => component.Category == SelectiveBomBuilder.Safety)))
            .Select(component => (IReadOnlyList<string>)new[]
            {
                component.Category, component.Description ?? string.Empty, component.Length > 0 ? PickTowerNumbers.Inches(component.Length) : string.Empty,
                PickTowerNumbers.Count(component.Quantity),
            }).ToList();

        private static IEnumerable<BomComponent> Structure(PickTowerPlans plans)
        {
            var rack = plans.Rack;
            var lines = Enumerable.Range(0, rack.Fronts.Count + 1).Where(line => PickTowerLayout.LineExists(rack, line))
                .GroupBy(line => (A: PickTowerLayout.IsLineRaised(rack, line, PickTowerSide.A), B: PickTowerLayout.IsLineRaised(rack, line, PickTowerSide.B)));
            foreach (var state in lines)
            {
                var count = state.Count();
                var headers = plans.Layout.Modules.Where(module => module.IsHeader).Select(module =>
                {
                    var frame = plans.Frame(rack.Height - plans.Layout.BaseOf(module.Zone, state.Key.A, state.Key.B));
                    return DynamicFrontGeometry.HeaderConfigurationAtPost(frame, frame.Modules[module.Index], plans.Catalog, 0);
                }).ToList();
                foreach (var component in BomBuilder.SystemComponents(headers, plans.Catalog)) yield return Times(component, count);

                var drawn = plans.Cut(state.Key.A, state.Key.B).LooseInstances;
                foreach (var group in drawn.Where(piece => piece.Role == HeaderBlockRole.Post).GroupBy(piece => (piece.PieceId, Length: LengthOf(piece))))
                    yield return LoosePost(plans, group.Key.PieceId, group.Key.Length, group.Count() * count);
                foreach (var group in drawn.Where(piece => piece.Role == HeaderBlockRole.Separator).GroupBy(piece => (piece.PieceId, Length: LengthOf(piece))))
                    yield return Single(SystemBomBuilder.Separator, group.Key.PieceId, plans.Catalog, group.Key.Length, group.Count() * count);
            }
        }

        // The botas, the lateral guards, the deflectors and the defenses: the same pieces the views draw.
        private static IEnumerable<BomComponent> Safety(PickTowerPlans plans) =>
            SystemBomBuilder.SafetyComponents(plans.Safety.Pieces.Select(piece => (piece.ElementId, piece.Length)), plans.Catalog);

        private static IEnumerable<BomComponent> Beds(PickTowerPlans plans)
        {
            var counts = new Dictionary<PickTowerBedKey, int>();
            for (var front = 1; front <= plans.Rack.Fronts.Count; front++)
                for (var level = 0; level < plans.Rack.LevelCount; level++)
                    foreach (var key in plans.BedsAt(front, level))
                        counts[key] = counts.TryGetValue(key, out var known) ? known + 1 : 1;
            foreach (var pair in counts)
            {
                var bed = plans.BedOf(pair.Key);
                var bom = bed.PushBack != null ? PushBackBomBuilder.Build(bed.PushBack, plans.Catalog) : SystemBomBuilder.Build(bed.Dynamic, plans.Catalog);
                foreach (var component in bom.Components.Where(component => BedCategories.Contains(component.Category))) yield return Times(component, pair.Value);
            }
        }

        private static double LengthOf(HeaderBlockInstance piece) => Math.Round(PickTowerPlans.Parameter(piece, SelectiveRackDefaults.LengthParam), 4);

        // A post alone, with its base plate: as the BOM of the Dinámico counts its own.
        private static BomComponent LoosePost(PickTowerPlans plans, string postId, double height, int quantity)
        {
            var post = Single(SystemBomBuilder.DerivedPost, postId, plans.Catalog, height, quantity);
            post.Description = SystemBomBuilder.DerivedPost;
            var pieces = new List<BomLine> { Piece(BomBuilder.Post, postId, plans.Catalog, height) };
            var plateId = DynamicFrontGeometry.PlateId(plans.Frame(plans.Rack.Height), plans.Catalog);
            if (!string.IsNullOrWhiteSpace(plateId)) pieces.Add(Piece(BomBuilder.BasePlate, plateId, plans.Catalog, 0));
            post.Pieces = pieces;
            return post;
        }

        private static BomComponent Single(string category, string id, RackCatalog catalog, double length, int quantity) => new BomComponent
        {
            Category = category,
            ProfileId = id,
            Description = catalog.DescribeId(id) ?? id,
            Length = length,
            Quantity = quantity,
            Pieces = new[] { Piece(category, id, catalog, length) },
        };

        private static BomLine Piece(string category, string id, RackCatalog catalog, double length) =>
            new BomLine { Category = category, ProfileId = id, Description = catalog.DescribeId(id) ?? id, Length = length, Quantity = 1 };

        private static BomComponent Times(BomComponent source, int count) => new BomComponent
        {
            Category = source.Category,
            ProfileId = source.ProfileId,
            Description = source.Description,
            Length = source.Length,
            Quantity = source.Quantity * count,
            Pieces = source.Pieces,
        };

        // Equal components of different lines, fronts and levels are one line of the BOM; the order is the one they came in, by category.
        private static IReadOnlyList<BomComponent> Merged(IEnumerable<BomComponent> components)
        {
            var merged = new List<BomComponent>();
            var known = new Dictionary<string, BomComponent>(StringComparer.Ordinal);
            foreach (var component in components)
            {
                var signature = Signature(component);
                if (known.TryGetValue(signature, out var same)) same.Quantity += component.Quantity;
                else merged.Add(known[signature] = component);
            }

            var order = merged.Select(component => component.Category).Distinct().ToList();
            return merged.OrderBy(component => order.IndexOf(component.Category)).ToList();
        }

        private static string Signature(BomComponent component) => string.Join("|",
            new[] { component.Category, component.ProfileId, component.Description, Text(component.Length) }
                .Concat(component.Pieces.Select(piece => piece.Category + "/" + piece.ProfileId + "/" + Text(piece.Length) + "x" + piece.Quantity.ToString(CultureInfo.InvariantCulture))));

        private static string Text(double value) => Math.Round(value, 4).ToString(CultureInfo.InvariantCulture);
    }
}
