using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// What a rack of any system gives to its calculated items (I-77-L02, ADR-0063 §§5 and 7): the BOM of what it draws, its measures
    /// (<see cref="RackItemMetrics"/>) and what it already counts by hand. The measures are computed only when a formula or the tab asks for them.
    /// </summary>
    public sealed class RackItemSource
    {
        private static readonly IReadOnlyDictionary<string, int> NothingByHand = new Dictionary<string, int>();

        private readonly Func<string, IReadOnlyDictionary<MetricId, MetricValue>> _measures;

        private RackItemSource(
            string kind, BillOfMaterials drawn, Func<string, IReadOnlyDictionary<MetricId, MetricValue>> measures, IReadOnlyDictionary<string, int> byHand = null)
        {
            Kind = kind;
            Drawn = drawn;
            ByHand = byHand ?? NothingByHand;
            _measures = measures;
        }

        /// <summary>The kind of the rack (<see cref="RackEmbedDocument"/>): which measures it has.</summary>
        internal string Kind { get; }

        /// <summary>The BOM of what the rack draws; null when it cannot be counted as it is.</summary>
        internal BillOfMaterials Drawn { get; }

        /// <summary>The rack can be counted as it is: it has a BOM and its measures have a value.</summary>
        public bool CanBeCounted => Drawn != null;

        /// <summary>The safety elements the rack counts with a number written by hand: an item with the same piece is added to it (ADR-0063, P-5).</summary>
        internal IReadOnlyDictionary<string, int> ByHand { get; }

        /// <summary>The measures of the rack for the formulas of its items.</summary>
        internal RackMetricResults MeasuresOf(string rackId)
            => RackMetricResults.Create(rackId, _measures(rackId), RackItemMetrics.ListOf(Kind).Select(row => row.Metric).ToList());

        /// <summary>A Selectivo: the BOM writes on what it reads, so the system is one resolved for this.</summary>
        public static RackItemSource Of(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null) return Without(RackEmbedDocument.KindSelective);
            var drawn = SelectiveBomBuilder.Build(system, catalog);
            return new RackItemSource(RackEmbedDocument.KindSelective, drawn, rackId => RackItemMetrics.Of(rackId, system, catalog, drawn), ByHandOf(system, catalog));
        }

        public static RackItemSource Of(DynamicRackSystem system, RackCatalog catalog)
        {
            if (system == null) return Without(RackEmbedDocument.KindDynamic);
            var drawn = SystemBomBuilder.Build(system, catalog);
            return new RackItemSource(RackEmbedDocument.KindDynamic, drawn, _ => RackItemMetrics.Of(system, drawn));
        }

        public static RackItemSource Of(PushBackSystem system, RackCatalog catalog)
        {
            if (system?.Structure == null) return Without(RackEmbedDocument.KindPushBack);
            var drawn = PushBackBomBuilder.Build(system, catalog);
            return new RackItemSource(RackEmbedDocument.KindPushBack, drawn, _ => RackItemMetrics.Of(system, drawn));
        }

        /// <summary>A line Cantilever; one that is blocked cannot be built, so it is not measured (its BOM is empty).</summary>
        public static RackItemSource Of(CantileverLineAssembly line)
        {
            if (line == null || line.IsBlocked) return Without(RackEmbedDocument.KindCantilever);
            var drawn = CantileverLineBomBuilder.Build(line);
            return new RackItemSource(RackEmbedDocument.KindCantilever, drawn, _ => RackItemMetrics.Of(line, drawn));
        }

        /// <summary>A picking tower (I-79, Lote 9); one with errors cannot be counted.</summary>
        public static RackItemSource Of(PickTowerRack rack, RackCatalog catalog)
        {
            if (rack == null || !PickTowerRules.IsValid(rack)) return Without(RackEmbedDocument.KindPickTower);
            var drawn = PickTowerBom.Build(rack, catalog);
            return new RackItemSource(RackEmbedDocument.KindPickTower, drawn, _ => RackItemMetrics.Of(rack, drawn));
        }

        /// <summary>A rack that cannot be counted as it is now: it has no BOM and its measures have no value.</summary>
        internal static RackItemSource Without(string kind) => new RackItemSource(kind, null, _ => RackItemMetrics.Without(kind));

        private static IReadOnlyDictionary<string, int> ByHandOf(SelectiveRackSystem system, RackCatalog catalog)
            => (system.SafetySelections ?? new List<SelectiveSafetySelection>())
                .Where(selection => selection?.Quantity > 0 && !string.IsNullOrWhiteSpace(selection.ElementId) && SelectiveBomBuilder.IsCountedByHand(
                    catalog?.SafetyElements?.FirstOrDefault(element => string.Equals(element?.Id, selection.ElementId, StringComparison.OrdinalIgnoreCase))))
                .GroupBy(selection => selection.ElementId.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Sum(selection => selection.Quantity), StringComparer.OrdinalIgnoreCase);
    }
}
