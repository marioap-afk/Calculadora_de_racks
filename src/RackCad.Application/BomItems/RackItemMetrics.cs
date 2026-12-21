using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Larguero;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.BomItems
{
    /// <summary>One measure of the racks of a system: its name in a formula (<c>Rack.Nombre</c>) and what it counts there.</summary>
    internal sealed record RackItemMetric(MetricId Metric, string Name, string Meaning)
    {
        internal string Written => "Rack." + Name;
    }

    /// <summary>
    /// The metrics of a rack a calculated item of the BOM may read, as <c>Rack.Nombre</c> (I-77, ADR-0063 §7 and P-4; the systems other than the
    /// Selectivo, I-77-L02, decisions §2). Each system has its list: the same word may count something else in another one. The first two are the
    /// ones of I-63; the others are of the items only, and the project summary does not compute them. What is a piece of the BOM is counted in
    /// the BOM of the rack itself, never again: a formula and the line beside it cannot disagree.
    /// </summary>
    public static class RackItemMetrics
    {
        public static readonly MetricId Fondos = Of("fondos");
        public static readonly MetricId Niveles = Of("niveles");
        public static readonly MetricId Postes = Of("postes");
        public static readonly MetricId PlacasBase = Of("placasBase");
        public static readonly MetricId Largueros = Of("largueros");
        public static readonly MetricId LarguerosIntermedios = Of("larguerosIntermedios");
        public static readonly MetricId Separadores = Of("separadores");
        public static readonly MetricId Camas = Of("camas");
        public static readonly MetricId PosicionesTarima = Of("posicionesTarima");
        public static readonly MetricId Columnas = Of("columnas");
        public static readonly MetricId Claros = Of("claros");
        public static readonly MetricId Caras = Of("caras");
        public static readonly MetricId Bases = Of("bases");
        public static readonly MetricId Brazos = Of("brazos");
        public static readonly MetricId Tensores = Of("tensores");

        // The BOM lists the reinforcement of a cabecera in a line of its own, and the one of a derived post as one more post.
        private const string PostesOfFlow = "los «Poste» del BOM: de las cabeceras y derivados; el refuerzo de una cabecera va aparte";

        // Each system with its measures, in the order its editor lists them.
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<RackItemMetric>> Catalogue =
            new Dictionary<string, IReadOnlyList<RackItemMetric>>(StringComparer.OrdinalIgnoreCase)
            {
                [RackEmbedDocument.KindSelective] = new RackItemMetric[]
                {
                    new(RackMetricIds.Frentes, "Frentes", "frentes del rack (los del fondo 1), también los vacíos"),
                    new(RackMetricIds.FrentesVacios, "FrentesVacios", "frentes sin ninguna tarima"),
                    new(Fondos, "Fondos", "fondos del rack"),
                    new(Niveles, "Niveles", "niveles de carga del frente que más tiene, con el del piso"),
                    new(Postes, "Postes", "postes de todas las cabeceras, como en el BOM"),
                    new(PlacasBase, "PlacasBase", "placas base, como en el BOM"),
                    new(Largueros, "Largueros", "largueros delanteros y traseros, como en el BOM"),
                    new(PosicionesTarima, "PosicionesTarima", "tarimas que caben en el rack, las de todos los fondos"),
                },
                [RackEmbedDocument.KindDynamic] = new RackItemMetric[]
                {
                    new(RackMetricIds.Frentes, "Frentes", "frentes del rack, también los que están en blanco"),
                    new(RackMetricIds.FrentesVacios, "FrentesVacios", "frentes en blanco"),
                    new(Niveles, "Niveles", "niveles de carga del frente que más tiene"),
                    new(Postes, "Postes", PostesOfFlow),
                    new(PlacasBase, "PlacasBase", "placas base, como en el BOM"),
                    new(Largueros, "Largueros", "largueros IN/OUT e intermedios, como en el BOM"),
                    new(LarguerosIntermedios, "LarguerosIntermedios", "solo los largueros intermedios, como en el BOM"),
                    new(Separadores, "Separadores", "separadores, como en el BOM"),
                    new(Camas, "Camas", "camas de rodillos, una por carril y nivel, como en el BOM"),
                    new(PosicionesTarima, "PosicionesTarima", "tarimas que caben en el rack: carriles por posiciones de fondo, en cada nivel"),
                },
                [RackEmbedDocument.KindPushBack] = new RackItemMetric[]
                {
                    new(RackMetricIds.Frentes, "Frentes", "frentes del rack, también los que no llevan camas"),
                    new(RackMetricIds.FrentesVacios, "FrentesVacios", "frentes sin ninguna cama"),
                    new(Niveles, "Niveles", "niveles de carga del frente que más tiene"),
                    new(Postes, "Postes", PostesOfFlow),
                    new(PlacasBase, "PlacasBase", "placas base, como en el BOM"),
                    new(Largueros, "Largueros", "largueros IN/OUT, de troquel redondo e intermedios, como en el BOM"),
                    new(LarguerosIntermedios, "LarguerosIntermedios", "solo los largueros intermedios, como en el BOM"),
                    new(Separadores, "Separadores", "separadores, como en el BOM"),
                    new(Camas, "Camas", "camas, una por carril y nivel, como en el BOM; una corrida es una"),
                    new(PosicionesTarima, "PosicionesTarima", "tarimas que caben en el rack: las de cada cama, con su fondo"),
                },
                [RackEmbedDocument.KindCantilever] = new RackItemMetric[]
                {
                    new(Columnas, "Columnas", "columnas de la línea, como en el BOM"),
                    new(Claros, "Claros", "claros entre columnas"),
                    new(Caras, "Caras", "1 si lleva brazos en un lado, 2 si los lleva en los dos"),
                    new(Niveles, "Niveles", "niveles de brazos de la columna que más tiene"),
                    new(Bases, "Bases", "bases, como en el BOM: una por columna y cara"),
                    new(Brazos, "Brazos", "brazos, como en el BOM"),
                    new(Separadores, "Separadores", "separadores, como en el BOM"),
                    new(Tensores, "Tensores", "tensores, como en el BOM"),
                },
                // I-79 (Lote 9, ADR-0081): a picking tower.
                [RackEmbedDocument.KindPickTower] = new RackItemMetric[]
                {
                    new(RackMetricIds.Frentes, "Frentes", "frentes de la torre, también los pasillos y los que están en blanco"),
                    new(RackMetricIds.FrentesVacios, "FrentesVacios", "frentes sin ninguna tarima: pasillos, en blanco o sin camas"),
                    new(Niveles, "Niveles", "niveles de carga de la torre, con el del piso"),
                    new(Postes, "Postes", PostesOfFlow),
                    new(PlacasBase, "PlacasBase", "placas base, como en el BOM"),
                    new(Largueros, "Largueros", "largueros IN/OUT, de troquel redondo e intermedios, como en el BOM, con los del piso de los pasillos; los del túnel no se cuentan"),
                    new(LarguerosIntermedios, "LarguerosIntermedios", "solo los largueros intermedios, como en el BOM"),
                    new(Separadores, "Separadores", "separadores, como en el BOM"),
                    new(Camas, "Camas", "camas, como en el BOM; un dinámico de lado a lado es una"),
                    new(PosicionesTarima, "PosicionesTarima", "tarimas que caben en la torre, con las del piso"),
                },
            };

        private static MetricId Of(string token) => new MetricId(MetricScope.Rack, token);

        /// <summary>The measures of the racks of a system, in the order its editor lists them.</summary>
        internal static IReadOnlyList<RackItemMetric> ListOf(string kind) => Catalogue[kind];

        /// <summary>The name of the member in a formula (<c>Rack.Frentes</c>), or null when no system has it.</summary>
        internal static string NameOf(MetricId metric) => Catalogue.Values.SelectMany(rows => rows).FirstOrDefault(row => row.Metric == metric)?.Name;

        /// <summary>The measures of a rack that cannot be counted as it is: none has a value.</summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Without(string kind)
            => ListOf(kind).ToDictionary(row => row.Metric, _ => MetricValue.Unavailable(UnavailableReason.Of(UnavailableReasonKind.ResolveFailed)));

        /// <summary>The measures of a Selectivo, from its resolved system and the BOM of what it draws (<see cref="SelectiveBomBuilder.Build"/>).</summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Of(string rackId, SelectiveRackSystem system, RackCatalog catalog, BillOfMaterials drawn)
        {
            var fronts = new SelectiveRackMetricProvider().Compute(
                new RackMetricInput(rackId, RackEmbedDocument.KindSelective, RackMetricPrerequisite.Resolved(system)));
            var fondos = Enumerable.Range(0, SelectiveDepthLayout.Count(system))
                .Select(fondo => SelectiveDepthLayout.BaysOfFondo(system, fondo) ?? new List<SelectiveBay>()).ToList();

            return new Dictionary<MetricId, MetricValue>
            {
                [RackMetricIds.Frentes] = fronts[RackMetricIds.Frentes],
                [RackMetricIds.FrentesVacios] = fronts[RackMetricIds.FrentesVacios],
                [Fondos] = MetricValue.Available(fondos.Count),
                [Niveles] = MetricValue.Available(fondos.SelectMany(bays => bays).Select(LevelsOf).DefaultIfEmpty(0).Max()),
                [Postes] = Pieces(drawn, BomBuilder.Post),
                [PlacasBase] = Pieces(drawn, BomBuilder.BasePlate),
                [Largueros] = Components(drawn, SelectiveBomBuilder.Beam),
                [PosicionesTarima] = MetricValue.Available(Positions(system, catalog, fondos)),
            };
        }

        /// <summary>The measures of a Dinámico, from its resolved system and the BOM of what it draws (<see cref="SystemBomBuilder.Build"/>).</summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Of(DynamicRackSystem system, BillOfMaterials drawn)
        {
            var fronts = system.Fronts.Where(front => front != null).ToList();
            return OfFlow(drawn, fronts.Count, fronts.Count(DynamicFrontActivation.IsBlank), fronts.Select(DynamicFrontActivation.EffectiveLoadLevels),
                fronts.Sum(front => DynamicFrontActivation.EffectiveLoadLevels(front) * LanesOf(front) * front.PalletsDeep));
        }

        /// <summary>
        /// The measures of a Push Back, from its resolved system and the BOM of what it draws (<see cref="PushBackBomBuilder.Build"/>). A composite
        /// one is measured by its physical camas, as its BOM is: two that meet are two, and one that runs through both sides is one.
        /// </summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Of(PushBackSystem system, BillOfMaterials drawn)
        {
            var fronts = system.Structure.Fronts.Where(front => front != null).ToList();
            if (system.IsComposite)
            {
                var runs = PushBackRuns.Resolve(system).Runs.Where(run => run.Front() != null).ToList();
                return OfFlow(drawn, fronts.Count, Enumerable.Range(0, fronts.Count).Count(slot => runs.All(run => run.Slot != slot)), runs.Select(run => run.Level),
                    runs.Sum(run => LanesOf(run.Front()) * PushBackCellDepth.Effective(run.Source, run.Front(), run.SourceLevel)));
            }

            return OfFlow(drawn, fronts.Count, fronts.Count(DynamicFrontActivation.IsBlank), fronts.Select(DynamicFrontActivation.EffectiveLoadLevels),
                fronts.Sum(front => Enumerable.Range(1, DynamicFrontActivation.EffectiveLoadLevels(front))
                    .Sum(level => LanesOf(front) * PushBackCellDepth.Effective(system, front, level))));
        }

        // The lanes of a front, as both BOMs count its camas.
        private static int LanesOf(DynamicRackFront front) => Math.Max(1, front.PalletCount);

        // What a Dinámico, a Push Back and a picking tower share: the same structure, counted in the same BOM. The Dinámico has no beam of round punches.
        private static IReadOnlyDictionary<MetricId, MetricValue> OfFlow(BillOfMaterials drawn, int fronts, int blank, IEnumerable<int> levels, int positions)
            => new Dictionary<MetricId, MetricValue>
            {
                [RackMetricIds.Frentes] = MetricValue.Available(fronts),
                [RackMetricIds.FrentesVacios] = MetricValue.Available(blank),
                [Niveles] = MetricValue.Available(levels.DefaultIfEmpty(0).Max()),
                [Postes] = Pieces(drawn, BomBuilder.Post),
                [PlacasBase] = Pieces(drawn, BomBuilder.BasePlate),
                [Largueros] = Components(drawn, SystemBomBuilder.InOutBeam, PushBackBomBuilder.HighEndBeam, SystemBomBuilder.IntermediateBeam, LargueroBomBuilder.Larguero),
                [LarguerosIntermedios] = Components(drawn, SystemBomBuilder.IntermediateBeam),
                [Separadores] = Components(drawn, SystemBomBuilder.Separator),
                [Camas] = Components(drawn, SystemBomBuilder.Cama),
                [PosicionesTarima] = MetricValue.Available(positions),
            };

        /// <summary>The measures of a picking tower, from its tables of positions and the BOM of what it draws (<see cref="PickTowerBom.Build(PickTowerRack, RackCatalog)"/>).</summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Of(PickTowerRack rack, BillOfMaterials drawn)
        {
            var positions = PickTowerPositions.Of(rack);
            var loaded = Enumerable.Range(1, rack.Fronts.Count).Count(front => Enumerable.Range(0, rack.LevelCount).Any(level =>
                PickTowerLayout.EffectiveThrough(rack, front, level) != null || !PickTowerLayout.EffectiveBed(rack, front, level, PickTowerSide.A).IsEmpty
                || !PickTowerLayout.EffectiveBed(rack, front, level, PickTowerSide.B).IsEmpty));
            return OfFlow(drawn, rack.Fronts.Count, rack.Fronts.Count - loaded, new[] { rack.LevelCount }, (int)Math.Min(int.MaxValue, positions.Sum(group => group.Total)));
        }

        /// <summary>The measures of a line Cantilever, from its resolved line and the BOM of what it draws (<see cref="CantileverLineBomBuilder.Build"/>).</summary>
        internal static IReadOnlyDictionary<MetricId, MetricValue> Of(CantileverLineAssembly line, BillOfMaterials drawn)
            => new Dictionary<MetricId, MetricValue>
            {
                [Columnas] = Pieces(drawn, CantileverStationBomBuilder.ColumnCategory),
                [Claros] = MetricValue.Available(line.IntervalCount),
                [Caras] = MetricValue.Available(line.Stations.Select(placement => placement.Station.ActiveSides.Count).DefaultIfEmpty(0).Max()),
                [Niveles] = MetricValue.Available(line.Stations.Select(placement => placement.Station.Levels.Count).DefaultIfEmpty(0).Max()),
                [Bases] = Pieces(drawn, CantileverStationBomBuilder.BaseCategory),
                [Brazos] = Components(drawn, CantileverStationBomBuilder.ArmCategory),
                [Separadores] = Components(drawn, CantileverLineBomBuilder.SeparatorCategory),
                [Tensores] = Components(drawn, CantileverLineBomBuilder.BraceCategory),
            };

        private static MetricValue Pieces(BillOfMaterials drawn, string category)
            => MetricValue.Available(drawn.Lines.Where(line => line.Category == category).Sum(line => line.Quantity));

        private static MetricValue Components(BillOfMaterials drawn, params string[] categories)
            => MetricValue.Available(drawn.Components.Where(component => categories.Contains(component.Category)).Sum(component => component.Quantity));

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
