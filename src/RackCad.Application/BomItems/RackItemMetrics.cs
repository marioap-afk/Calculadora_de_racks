using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.BomItems
{
    /// <summary>
    /// The metrics of a rack a calculated item of the BOM may read, as <c>Rack.Nombre</c> (I-77, ADR-0063 §7 and P-4). The first two are the
    /// ones of I-63; the others are of the items only, and the project summary does not compute them. What is a piece of the BOM is counted in
    /// the BOM of the rack itself, never again: a formula and the line beside it cannot disagree.
    /// </summary>
    public static class RackItemMetrics
    {
        public static readonly MetricId Fondos = new MetricId(MetricScope.Rack, "fondos");
        public static readonly MetricId Niveles = new MetricId(MetricScope.Rack, "niveles");
        public static readonly MetricId Postes = new MetricId(MetricScope.Rack, "postes");
        public static readonly MetricId PlacasBase = new MetricId(MetricScope.Rack, "placasBase");
        public static readonly MetricId Largueros = new MetricId(MetricScope.Rack, "largueros");
        public static readonly MetricId PosicionesTarima = new MetricId(MetricScope.Rack, "posicionesTarima");

        // Each one with its name in a formula and what it counts, in the order the editor lists them.
        private static readonly (MetricId Metric, string Name, string Meaning)[] Catalogue =
        {
            (RackMetricIds.Frentes, "Frentes", "frentes del rack (los del fondo 1), también los vacíos"),
            (RackMetricIds.FrentesVacios, "FrentesVacios", "frentes sin ninguna tarima"),
            (Fondos, "Fondos", "fondos del rack"),
            (Niveles, "Niveles", "niveles de carga del frente que más tiene, con el del piso"),
            (Postes, "Postes", "postes de todas las cabeceras, como en el BOM"),
            (PlacasBase, "PlacasBase", "placas base, como en el BOM"),
            (Largueros, "Largueros", "largueros delanteros y traseros, como en el BOM"),
            (PosicionesTarima, "PosicionesTarima", "tarimas que caben en el rack, las de todos los fondos"),
        };

        /// <summary>The metrics of an item, in the order the editor lists them.</summary>
        public static IReadOnlyList<MetricId> All { get; } = Catalogue.Select(row => row.Metric).ToList();

        /// <summary>The name of the member in a formula (<c>Rack.Frentes</c>), or null when it is not a metric of an item.</summary>
        internal static string NameOf(MetricId metric) => Catalogue.FirstOrDefault(row => row.Metric == metric).Name;

        /// <summary>Each metric as it is written and what it counts, for the help of the editor.</summary>
        public static IReadOnlyList<(string Written, string Meaning)> Help { get; } = Catalogue.Select(row => ("Rack." + row.Name, row.Meaning)).ToList();

        /// <summary>
        /// The metrics of a Selectivo, from its resolved system and the BOM of what it draws (<see cref="SelectiveBomBuilder.Build"/>); with no
        /// system, because the rack cannot be resolved as it is, none of them has a value.
        /// </summary>
        public static RackMetricResults Of(string rackId, SelectiveRackSystem system, RackCatalog catalog, BillOfMaterials drawn)
        {
            if (system == null)
                return RackMetricResults.Create(rackId, All.ToDictionary(metric => metric,
                    _ => MetricValue.Unavailable(UnavailableReason.Of(UnavailableReasonKind.ResolveFailed))), All);
            if (drawn == null) throw new ArgumentNullException(nameof(drawn));

            var fronts = new SelectiveRackMetricProvider().Compute(
                new RackMetricInput(rackId, RackEmbedDocument.KindSelective, RackMetricPrerequisite.Resolved(system)));
            var fondos = Enumerable.Range(0, SelectiveDepthLayout.Count(system))
                .Select(fondo => SelectiveDepthLayout.BaysOfFondo(system, fondo) ?? new List<SelectiveBay>()).ToList();
            int Pieces(string category) => drawn.Lines.Where(line => line.Category == category).Sum(line => line.Quantity);

            return RackMetricResults.Create(rackId, new Dictionary<MetricId, MetricValue>
            {
                [RackMetricIds.Frentes] = fronts[RackMetricIds.Frentes],
                [RackMetricIds.FrentesVacios] = fronts[RackMetricIds.FrentesVacios],
                [Fondos] = MetricValue.Available(fondos.Count),
                [Niveles] = MetricValue.Available(fondos.SelectMany(bays => bays).Select(LevelsOf).DefaultIfEmpty(0).Max()),
                [Postes] = MetricValue.Available(Pieces(BomBuilder.Post)),
                [PlacasBase] = MetricValue.Available(Pieces(BomBuilder.BasePlate)),
                [Largueros] = MetricValue.Available(drawn.Components.Where(component => component.Category == SelectiveBomBuilder.Beam).Sum(component => component.Quantity)),
                [PosicionesTarima] = MetricValue.Available(Positions(system, catalog, fondos)),
            }, All);
        }

        // A level of load is one with a larguero, or the floor when the bottom pallet rests on it.
        private static int LevelsOf(SelectiveBay bay) => bay.Levels.Count + (bay.FloorPalletCount > 0 ? 1 : 0);

        // The rows of pallets «Mostrar tarimas» draws, in every fondo: the places the rack really has, with its half fronts and its empty ones.
        private static int Positions(SelectiveRackSystem system, RackCatalog catalog, IEnumerable<IList<SelectiveBay>> fondos)
        {
            var troquels = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs;
            return fondos.Sum(bays => bays.Select((bay, front) => front < troquels.Count
                ? SelectiveFrontalBuilder.PalletRows(bay, troquels[front], SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View)).Sum(row => row.Count)
                : 0).Sum());
        }
    }
}
