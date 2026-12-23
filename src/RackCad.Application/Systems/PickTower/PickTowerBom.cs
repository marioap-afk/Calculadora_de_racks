using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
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
    /// Dinámico and of the Push Back, one bed at a time; the safety elements (Lote 9) and the floors of the aisles (Lote 11) are the pieces the
    /// views draw. The tunnel beams are counted only with the steel of the tunnels on (Lote 16): its rigid frames, its beams and its separators of frames, in the
    /// structure, as I-88 counts them; with it off they are not drawn nor counted. Pallets never are. Each component says its part (Lote 14, <see cref="BomParts"/>):
    /// the structure, each Push Back and Dinámico by its pallets deep, the «Paso de gato» and the safety; equal pieces of two parts are two lines.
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

        internal static BillOfMaterials Build(PickTowerPlans plans)
        {
            plans.Require();
            // The entrance guides of the beds go after the rest of the safety, as in the table of the structure of the drawing.
            var beds = Beds(plans).ToList();
            var parted = In(BomParts.Structure, Structure(plans)).Concat(beds.Where(component => component.Part != BomParts.Safety))
                .Concat(In(BomParts.Walkway, plans.Floors.Components())).Concat(In(BomParts.Safety, Safety(plans))).Concat(beds.Where(component => component.Part == BomParts.Safety));
            return new BillOfMaterials(Merged(parted, RanksOf(plans)));
        }

        // Lote 14: the parts in the order the BOM lists them: the structure, the Push Back and then the Dinámico from the shortest, the floors and the safety.
        private static Func<string, (int, int)> RanksOf(PickTowerPlans plans)
        {
            var ranks = new Dictionary<string, (int, int)>(StringComparer.Ordinal) { [BomParts.Structure] = (0, 0), [BomParts.Walkway] = (3, 0), [BomParts.Safety] = (4, 0) };
            foreach (var key in BedCounts(plans).Keys) ranks[PartOf(key)] = (key.Kind == PickTowerBedKind.PushBack ? 1 : 2, key.Pallets);
            return part => part != null && ranks.TryGetValue(part, out var rank) ? rank : (5, 0);
        }

        /// <summary>The part of the components of a bed: a Push Back or a Dinámico of its pallets deep (the one from side to side is a Dinámico).</summary>
        internal static string PartOf(PickTowerBedKey key) => key.Kind == PickTowerBedKind.PushBack ? BomParts.PushBack(key.Pallets) : BomParts.Dynamic(key.Pallets);

        private static IEnumerable<BomComponent> In(string part, IEnumerable<BomComponent> components) => components.Select(component => Times(component, 1, part));

        /// <summary>The heads of the table of the pieces of the structure.</summary>
        internal static IReadOnlyList<string> Heads { get; } = new[] { "Pieza", "Descripción", "Medida", "Cantidad" };

        internal static IReadOnlyList<IReadOnlyList<string>> StructureRows(PickTowerPlans plans) => Merged(Structure(plans).Concat(plans.Floors.Components()).Concat(Safety(plans))
                .Concat(Beds(plans).Where(component => component.Category == SelectiveBomBuilder.Safety)))
            .Select(component => (IReadOnlyList<string>)new[]
            {
                component.Category, component.Description ?? string.Empty, component.Length > 0 ? PickTowerNumbers.Inches(component.Length) : string.Empty,
                PickTowerNumbers.Count(component.Quantity),
            }).ToList();

        private static IEnumerable<BomComponent> Structure(PickTowerPlans plans)
        {
            foreach (var state in plans.Layout.Lines.GroupBy(line => line.Key))
            {
                var (line, count) = (state.First(), state.Count());
                var headers = plans.Layout.Modules.Where(module => module.IsHeader).Select(module =>
                {
                    var frame = plans.Frame(line.Spans[module.Index].Height);
                    return DynamicFrontGeometry.HeaderConfigurationAtPost(frame, frame.Modules[module.Index], plans.Catalog, 0);
                }).ToList();
                foreach (var component in BomBuilder.SystemComponents(headers, plans.Catalog)) yield return Times(component, count);

                var drawn = plans.Cut(line.Line).LooseInstances;
                foreach (var group in LoosePosts(drawn).GroupBy(post => (post.Primary.PieceId, Length: LengthOf(post.Primary),
                             Reinforcement: post.Reinforcement == null ? 0 : LengthOf(post.Reinforcement))))
                    yield return LoosePost(plans, group.Key.PieceId, group.Key.Length, group.Key.Reinforcement, group.Count() * count);
                foreach (var group in drawn.Where(piece => piece.Role == HeaderBlockRole.Separator).GroupBy(piece => (piece.PieceId, Length: LengthOf(piece))))
                    yield return Single(SystemBomBuilder.Separator, group.Key.PieceId, plans.Catalog, group.Key.Length, group.Count() * count);
            }

            // Lote 16: the steel of the tunnels, after the headers that stand on it.
            foreach (var component in plans.Steel.Components()) yield return component;
        }

        // The botas, the lateral guards, the deflectors and the defenses: the same pieces the views draw.
        private static IEnumerable<BomComponent> Safety(PickTowerPlans plans) =>
            SystemBomBuilder.SafetyComponents(plans.Safety.Pieces.Select(piece => (piece.ElementId, piece.Length)), plans.Catalog);

        // Each bed with its largueros in the part of its system; its entrance guides are of the safety, as the page «Seguridad» puts them.
        private static IEnumerable<BomComponent> Beds(PickTowerPlans plans)
        {
            foreach (var pair in BedCounts(plans))
            {
                var bed = plans.BedOf(pair.Key);
                var bom = bed.PushBack != null ? PushBackBomBuilder.Build(bed.PushBack, plans.Catalog) : SystemBomBuilder.Build(bed.Dynamic, plans.Catalog);
                foreach (var component in bom.Components.Where(component => BedCategories.Contains(component.Category)))
                    yield return Times(component, pair.Value, component.Category == SelectiveBomBuilder.Safety ? BomParts.Safety : PartOf(pair.Key));
            }
        }

        // How many of each bed the tower has, in the order of its fronts and levels.
        private static Dictionary<PickTowerBedKey, int> BedCounts(PickTowerPlans plans)
        {
            var counts = new Dictionary<PickTowerBedKey, int>();
            for (var front = 1; front <= plans.Rack.Fronts.Count; front++)
                for (var level = 0; level < plans.Rack.LevelCount; level++)
                    foreach (var key in plans.BedsAt(front, level))
                        counts[key] = counts.TryGetValue(key, out var known) ? known + 1 : 1;
            return counts;
        }

        private static double LengthOf(HeaderBlockInstance piece) => Math.Round(PickTowerPlans.Parameter(piece, SelectiveRackDefaults.LengthParam), 4);

        /// <summary>
        /// Lote 15: the loose posts of a lateral, each with its reinforcement or null. The engine of the Dinámico draws a reinforced one as its post on
        /// a base plate and, right after it, the second post with no plate of its own.
        /// </summary>
        internal static IEnumerable<(HeaderBlockInstance Primary, HeaderBlockInstance Reinforcement)> LoosePosts(IReadOnlyList<HeaderBlockInstance> drawn)
        {
            var plates = drawn.Where(piece => piece.Role == HeaderBlockRole.BasePlate).Select(piece => piece.ConnectionAnchor).ToList();
            HeaderBlockInstance primary = null;
            foreach (var post in drawn.Where(piece => piece.Role == HeaderBlockRole.Post))
            {
                if (primary != null && !plates.Any(at => Math.Abs(at.X - post.ConnectionAnchor.X) < 1e-6 && Math.Abs(at.Y - post.ConnectionAnchor.Y) < 1e-6))
                {
                    yield return (primary, post);
                    primary = null;
                    continue;
                }

                if (primary != null) yield return (primary, null);
                primary = post;
            }

            if (primary != null) yield return (primary, null);
        }

        // A post alone, with its base plate, and with its reinforcement (Lote 15): as the BOM of the Dinámico counts its own, two posts on one plate
        // when the header is structural and a plate under each when it is formed.
        private static BomComponent LoosePost(PickTowerPlans plans, string postId, double height, double reinforcement, int quantity)
        {
            var reinforced = reinforcement > 0;
            var category = reinforced ? SystemBomBuilder.ReinforcedPost : SystemBomBuilder.DerivedPost;
            var post = Single(category, postId, plans.Catalog, height, quantity);
            post.Description = category;
            var pieces = new List<BomLine> { Piece(BomBuilder.Post, postId, plans.Catalog, height) };
            if (reinforced) pieces.Add(Piece(BomBuilder.Post, postId, plans.Catalog, reinforcement));
            var plateId = DynamicFrontGeometry.PlateId(plans.Frame(plans.Rack.Height), plans.Catalog);
            if (!string.IsNullOrWhiteSpace(plateId))
            {
                var plate = Piece(BomBuilder.BasePlate, plateId, plans.Catalog, 0);
                if (reinforced && HeaderConstructionRules.For(plans.Rack.Construction).ReinforcementHasOwnBasePlate) plate.Quantity = 2;
                pieces.Add(plate);
            }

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

        private static BomComponent Times(BomComponent source, int count, string part = null) => new BomComponent
        {
            Category = source.Category,
            ProfileId = source.ProfileId,
            Description = source.Description,
            Length = source.Length,
            Quantity = source.Quantity * count,
            Pieces = source.Pieces,
            Part = part ?? source.Part,
        };

        // Equal components of different lines, fronts and levels are one line of the BOM; the order is the one they came in, by category. With the
        // ranks of the parts (Lote 14), the same piece in two parts is two lines, and the parts go in their order, each by category.
        private static IReadOnlyList<BomComponent> Merged(IEnumerable<BomComponent> components, Func<string, (int, int)> ranks = null)
        {
            var merged = new List<BomComponent>();
            var known = new Dictionary<string, BomComponent>(StringComparer.Ordinal);
            foreach (var component in components)
            {
                var signature = (ranks == null ? string.Empty : component.Part + "#") + Signature(component);
                if (known.TryGetValue(signature, out var same)) same.Quantity += component.Quantity;
                else merged.Add(known[signature] = component);
            }

            var order = merged.Select(component => component.Category).Distinct().ToList();
            return ranks == null
                ? merged.OrderBy(component => order.IndexOf(component.Category)).ToList()
                : merged.OrderBy(component => ranks(component.Part)).ThenBy(component => order.IndexOf(component.Category)).ToList();
        }

        private static string Signature(BomComponent component) => string.Join("|",
            new[] { component.Category, component.ProfileId, component.Description, Text(component.Length) }
                .Concat(component.Pieces.Select(piece => piece.Category + "/" + piece.ProfileId + "/" + Text(piece.Length) + "x" + piece.Quantity.ToString(CultureInfo.InvariantCulture))));

        private static string Text(double value) => Math.Round(value, 4).ToString(CultureInfo.InvariantCulture);
    }
}
