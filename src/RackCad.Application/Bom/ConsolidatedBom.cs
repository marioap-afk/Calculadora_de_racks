using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RackCad.Application.Bom
{
    /// <summary>One rack's contribution to a drawing-wide BOM: its name, kind label, how many copies it has, and its
    /// own bill of materials (a component tree for a system, or flat pieces for a cama).</summary>
    public sealed class ConsolidatedRackBom
    {
        public string Name { get; set; }
        public string Kind { get; set; }
        public int Copies { get; set; } = 1;
        public BillOfMaterials Bom { get; set; }

        /// <summary>Piece count of this rack (for the breakdown grid).</summary>
        public int Piezas => Bom?.TotalPieces ?? 0;

        /// <summary>Component count of this rack (0 for a flat/cama BOM).</summary>
        public int Componentes => Bom?.TotalComponents ?? 0;
    }

    /// <summary>
    /// The whole drawing's bill of materials: a per-rack breakdown plus a GRAND TOTAL. The grand total is a COMPONENT
    /// BOM — every rack's components (cabeceras, largueros, camas) merged ×copies across the drawing — matching how each
    /// rack's own BOM reads. Its <see cref="BillOfMaterials.Lines"/> still exposes the flattened piece total.
    /// </summary>
    public sealed class ConsolidatedBom
    {
        public ConsolidatedBom(IReadOnlyList<ConsolidatedRackBom> racks, BillOfMaterials grandTotal)
        {
            Racks = racks ?? new List<ConsolidatedRackBom>();
            GrandTotal = grandTotal ?? new BillOfMaterials(new List<BomLine>());
        }

        public IReadOnlyList<ConsolidatedRackBom> Racks { get; }
        public BillOfMaterials GrandTotal { get; }

        /// <summary>Whether some rack has calculated items (I-77): only then the files have the column «Calculadas».</summary>
        public bool HasCalculated => Racks.Any(rack => rack?.Bom?.HasCalculated == true);

        public int RackCount => Racks.Count;
        public int TotalCopies => Racks.Sum(r => Math.Max(1, r.Copies));

        /// <summary>I-79 Lote 14: some rack has parts (a picking tower): only then the page and the files of the drawing have «Parte».</summary>
        public bool HasParts => Racks.Any(rack => rack?.Bom?.HasParts == true);

        /// <summary>The parts of the drawing, in the order of its racks; empty when no rack has parts.</summary>
        public IReadOnlyList<string> Parts => !HasParts ? (IReadOnlyList<string>)Array.Empty<string>()
            : Racks.Where(rack => rack?.Bom != null).SelectMany(rack => rack.Bom.HasParts ? rack.Bom.Parts : new[] { ConsolidatedBomBuilder.KindOf(rack) })
                .Distinct(StringComparer.Ordinal).ToList();

        /// <summary>The part of a component of a rack: its own in a rack with parts, and the system of the rack in any other.</summary>
        public static string PartOf(ConsolidatedRackBom rack, BomComponent component)
            => rack?.Bom?.HasParts == true ? rack.Bom.PartOf(component) : ConsolidatedBomBuilder.KindOf(rack);
    }

    public static class ConsolidatedBomBuilder
    {
        internal const string TooManyText = "El dibujo suma más piezas de las que se pueden contar: revisa las cantidades de «Partidas del BOM».";

        /// <summary>Assembles the per-rack list + a COMPONENT grand total (every rack's components merged ×copies). Racks
        /// with a null BOM are skipped. Only the same commercial item collapses across racks (<see cref="TotalKeyOf"/>, I-83).</summary>
        public static ConsolidatedBom Build(IEnumerable<ConsolidatedRackBom> racks)
        {
            var list = (racks ?? Enumerable.Empty<ConsolidatedRackBom>())
                .Where(rack => rack != null && rack.Bom != null)
                .ToList();

            var byKey = new Dictionary<string, BomComponent>(StringComparer.Ordinal);
            var order = new List<string>();
            var pieces = 0L;

            foreach (var rack in list)
            {
                var copies = Math.Max(1, rack.Copies);
                var loose = !rack.Bom.IsComponentBased;
                foreach (var component in ComponentsOf(rack))
                {
                    // I-77: a formula may give many pieces, and a number that does not fit would come out negative.
                    pieces += (long)component.Quantity * copies * Math.Max(1, (component.Pieces ?? new List<BomLine>()).Sum(piece => piece.Quantity));
                    if (pieces > int.MaxValue) throw new InvalidOperationException(TooManyText);

                    var key = TotalKeyOf(component, loose);
                    if (!byKey.TryGetValue(key, out var total))
                    {
                        total = new BomComponent
                        {
                            Category = component.Category,
                            ProfileId = component.ProfileId,
                            Description = component.Description,
                            Length = component.Length,
                            Quantity = 0,
                            Pieces = component.Pieces
                        };
                        byKey[key] = total;
                        order.Add(key);
                    }

                    total.Quantity += component.Quantity * copies;
                    total.Calculated += component.Calculated * copies;
                }
            }

            return new ConsolidatedBom(list, new BillOfMaterials(order.Select(k => byKey[k]).ToList()));
        }

        /// <summary>
        /// I-79 Lote 14: the total of the drawing of ONE part (<see cref="ConsolidatedBom.Parts"/>): the components of that part of each rack
        /// with parts, and every rack of another system whose system it is, ×copies, merged as the whole total is.
        /// </summary>
        public static ConsolidatedBom OfPart(ConsolidatedBom consolidated, string part)
        {
            var racks = new List<ConsolidatedRackBom>();
            foreach (var rack in consolidated?.Racks ?? new List<ConsolidatedRackBom>())
            {
                if (rack?.Bom == null) continue;
                var bom = rack.Bom.HasParts ? rack.Bom.OfPart(part) : string.Equals(KindOf(rack), part, StringComparison.Ordinal) ? rack.Bom : null;
                if (bom == null || (bom.Components.Count == 0 && bom.Lines.Count == 0)) continue;
                racks.Add(new ConsolidatedRackBom { Name = rack.Name, Kind = rack.Kind, Copies = rack.Copies, Bom = bom });
            }

            return Build(racks);
        }

        /// <summary>The words of the system of a rack, as its BOM names it in the total: «Rack» when it has none.</summary>
        internal static string KindOf(ConsolidatedRackBom rack) => string.IsNullOrWhiteSpace(rack?.Kind) ? "Rack" : rack.Kind;

        /// <summary>A rack's components: its own for a component BOM; for a flat BOM (cama, standalone cabecera) the whole
        /// rack is ONE component (kind-labelled) whose pieces are its lines.</summary>
        private static IReadOnlyList<BomComponent> ComponentsOf(ConsolidatedRackBom rack)
        {
            if (rack.Bom.IsComponentBased)
            {
                return rack.Bom.Components;
            }

            return new List<BomComponent>
            {
                new BomComponent
                {
                    Category = KindOf(rack),
                    ProfileId = string.Empty,
                    Description = rack.Name,
                    Length = 0.0,
                    Quantity = 1,
                    Pieces = rack.Bom.Lines
                }
            };
        }

        /// <summary>
        /// T4 bom (BM-08): where each component of the grand total comes from, aligned with <see cref="ConsolidatedBom.GrandTotal"/>: the
        /// racks that add to it (each with its quantity in ONE copy and its copies) and the distinct descriptions that the merge joins. Since
        /// I-83 (H81) only loose racks (a cabecera or a cama alone, whose description is the rack's name) can join descriptions: the total
        /// keeps the first name. It recomputes nothing of the sum; the page says what the total already does.
        /// </summary>
        public static IReadOnlyList<ConsolidatedComponentProvenance> Provenance(ConsolidatedBom consolidated)
        {
            var result = new List<ConsolidatedComponentProvenance>();
            if (consolidated == null) return result;

            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var rack in consolidated.Racks.Where(rack => rack != null && rack.Bom != null))
            {
                var copies = Math.Max(1, rack.Copies);
                var loose = !rack.Bom.IsComponentBased;
                foreach (var component in ComponentsOf(rack))
                {
                    var key = TotalKeyOf(component, loose);
                    if (!index.TryGetValue(key, out var at))
                    {
                        at = result.Count;
                        index[key] = at;
                        result.Add(new ConsolidatedComponentProvenance(new List<ConsolidatedComponentSource>(), new List<string>()));
                    }

                    var provenance = result[at];
                    ((List<ConsolidatedComponentSource>)provenance.Sources).Add(new ConsolidatedComponentSource(rack.Name, component.Quantity, copies));
                    var description = Clean(component.Description);
                    if (!provenance.Descriptions.Any(seen => Same(seen) == Same(description))) ((List<string>)provenance.Descriptions).Add(description);
                }
            }

            return result;
        }

        /// <summary>
        /// The key of the merge of the grand total (I-83, H81): the commercial identity of the item. Category, profile, description, length and
        /// recipe, where each piece counts with its description too. Text is compared without case, without the spaces at its ends and with
        /// every run of spaces or line breaks as one space (a custom piece is the same with any case and any spacing, I-77 Lote 3, and the
        /// catalog label of a drawn piece is not collapsed while the one of an item is); the recipe is
        /// order-free and a piece split in two equal lines is the same piece. The description of a loose rack is its name and is left out
        /// (<paramref name="loose"/>): two loose racks with the same pieces are the same item, as before I-83. «Calculadas» is not identity.
        /// </summary>
        internal static string TotalKeyOf(BomComponent component, bool loose)
            => Same(component.Category) + KeySeparator
               + Same(component.ProfileId) + KeySeparator
               + (loose ? string.Empty : Same(component.Description)) + KeySeparator
               + Math.Round(component.Length, 4).ToString("R", CultureInfo.InvariantCulture) + KeySeparator
               + Recipe(component.Pieces);

        private static string Clean(string text) => (text ?? string.Empty).Trim();

        private static string Same(string text) => string.Join(" ", Clean(text).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

        private static string Recipe(IReadOnlyList<BomLine> pieces)
            => string.Join(KeySeparator + KeySeparator, (pieces ?? new List<BomLine>())
                .GroupBy(p => string.Join(KeySeparator, Same(p.Category), Same(p.ProfileId), Same(p.Description),
                    p.Length.ToString("0.##", CultureInfo.InvariantCulture)), StringComparer.Ordinal)
                .Select(g => g.Key + KeySeparator + g.Sum(p => (long)p.Quantity).ToString(CultureInfo.InvariantCulture))
                .OrderBy(k => k, StringComparer.Ordinal));

        // The key of the merge of the items of ONE rack (RackBomItems, I-77): category, length and recipe, without profile or description
        // (the separator is the control character U+0001). It is no longer the key of the grand total (I-83) and does not change here.
        internal static string KeyOf(BomComponent component)
            => (component.Category ?? string.Empty) + KeySeparator
               + Math.Round(component.Length, 4).ToString("R", CultureInfo.InvariantCulture) + KeySeparator
               + Signature(component.Pieces);

        private static readonly string KeySeparator = ((char)0x01).ToString();

        private static string Signature(IReadOnlyList<BomLine> pieces)
            => string.Join("|", (pieces ?? new List<BomLine>())
                .OrderBy(p => p.Category, StringComparer.Ordinal)
                .ThenBy(p => p.ProfileId, StringComparer.Ordinal)
                .ThenBy(p => p.Length)
                .Select(p => string.Format(CultureInfo.InvariantCulture, "{0}~{1}~{2:0.##}~{3}", p.Category, p.ProfileId, p.Length, p.Quantity)));
    }

    /// <summary>One rack that adds to a component of the grand total: its name, its quantity in ONE copy and its copies (T4 bom, BM-08).</summary>
    public sealed record ConsolidatedComponentSource(string RackName, int QuantityPerCopy, int Copies);

    /// <summary>Where one component of the grand total comes from, and the distinct descriptions it joins (T4 bom, BM-08).</summary>
    public sealed record ConsolidatedComponentProvenance(IReadOnlyList<ConsolidatedComponentSource> Sources, IReadOnlyList<string> Descriptions)
    {
        /// <summary>The merge joined components with different descriptions (finding of I-68): the row says so; the sum does not change.</summary>
        public bool JoinsDescriptions => Descriptions.Count > 1;
    }
}
