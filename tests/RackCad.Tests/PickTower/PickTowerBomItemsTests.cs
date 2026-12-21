using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Domain.Systems.PickTower.PickTowerSide;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 9, ADR-0081): «Partidas del BOM» of a picking tower, with the measures of the tower; what a write of the page puts in its views;
    /// and the table «Seguridad por poste», counted from the very pieces the views draw.
    /// </summary>
    public class PickTowerBomItemsTests
    {
        private const string Id = "TOR-1";

        private static ProjectVariablesReadResult Registry(double n = 3.0) => Read(DynamicLinkedPropertyTests.Register(n, 50.0));

        private static PickTowerRack Example(string name = "Torre 3") => PickTowerExample.Create(PickTowerTestKit.Catalog) with { Name = name };

        private static RackItemSource Source(PickTowerRack rack) => RackItemSource.Of(rack, PickTowerTestKit.Catalog);

        private static BomItemContext Context(PickTowerRack rack, ProjectVariablesReadResult registry = null)
        {
            var context = RackBomItems.ContextOf(Id, RackEmbedDocument.KindPickTower, () => Source(rack), registry ?? Registry(), out var error);
            Assert.True(context != null, error);
            return context;
        }

        private static Dictionary<string, double?> Measures(PickTowerRack rack) =>
            Context(rack).Measures.ToDictionary(measure => measure.Written.Replace("Rack.", string.Empty), measure => measure.Value);

        private static BomItemDocument Item(string formula, PickTowerRack rack = null)
        {
            var typed = Context(rack ?? Example()).Type(formula);
            Assert.True(typed.Stored != null, typed.Error);
            var piece = BomPieces.Of(PickTowerTestKit.Catalog).First(known => known.Category == SelectiveBomBuilder.Separador);
            return new BomItemDocument { Id = Guid.NewGuid().ToString("D"), PieceId = piece.Id, Quantity = typed.Stored };
        }

        /// <summary>The views of the tower, as an insertion leaves them in the drawing.</summary>
        private static List<RackEmbedDocument> Drawn(PickTowerRack rack, params BomItemDocument[] items)
        {
            var design = PickTowerDesign.JsonOf(rack, items: items.Length == 0 ? null : items);
            return PickTowerViews.KeysOf(rack, PickTowerViewSet.Sections)
                .Select(key => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, Id, rack.Name, key))).ToList();
        }

        private static int Pieces(BillOfMaterials bom, string category) => bom.Lines.Where(line => line.Category == category).Sum(line => line.Quantity);

        private static int Components(BillOfMaterials bom, string category) => bom.Components.Where(component => component.Category == category).Sum(component => component.Quantity);

        // ------------------------------------------------------------------ the measures

        [Fact]
        public void TheMeasuresAreTheOnesOfItsBomAndItsPositions()
        {
            var rack = Example();
            var (bom, measures) = (Source(rack).Drawn, Measures(rack));
            Assert.Equal((34, 2, 4), (measures["Frentes"], measures["FrentesVacios"], measures["Niveles"])); // the aisle of the 7 and its pair, and the floor is a level
            Assert.Equal(Pieces(bom, BomBuilder.Post), measures["Postes"]);
            Assert.Equal(Pieces(bom, BomBuilder.BasePlate), measures["PlacasBase"]);
            Assert.Equal(Components(bom, SystemBomBuilder.Cama), measures["Camas"]);
            Assert.Equal(Components(bom, SystemBomBuilder.Separator), measures["Separadores"]);
            Assert.Equal(Components(bom, SystemBomBuilder.IntermediateBeam), measures["LarguerosIntermedios"]);
            Assert.True(measures["Largueros"] > measures["LarguerosIntermedios"] && measures["LarguerosIntermedios"] > 0);
            Assert.Equal(PickTowerPositions.Of(rack).Sum(group => group.Total), measures["PosicionesTarima"]);
            // Lote 13: the bed from face to face is a Dinámico, as the Owner says, and it is one bed.
            Assert.Equal("camas, como en el BOM; un dinámico de lado a lado es una",
                RackItemMetrics.ListOf(RackEmbedDocument.KindPickTower).Single(metric => metric.Metric == RackItemMetrics.Camas).Meaning);

            // A front without beds is a front, and an empty one.
            var emptied = rack with { Fronts = rack.Fronts.Select((front, i) => i == 0 ? front with { Use = PickTowerFrontUse.Blank } : front).ToList() };
            Assert.Equal((34.0, 3.0), (Measures(emptied)["Frentes"], Measures(emptied)["FrentesVacios"]));

            // So is one whose cells say «nothing» with a number of pallets left (review of Lote 9).
            var none = new PickTowerCell(new PickTowerBed(PickTowerBedKind.None, 4), new PickTowerBed(PickTowerBedKind.None, 4), null);
            var left = rack with { Fronts = rack.Fronts.Select((front, i) => i == 0 ? front with { Cells = front.Cells.Select(_ => none).ToList() } : front).ToList() };
            Assert.Equal((34.0, 3.0), (Measures(left)["Frentes"], Measures(left)["FrentesVacios"]));

            // One that cannot be drawn cannot be counted either.
            Assert.False(Source(rack with { HeaderDepth = 1 }).CanBeCounted);
        }

        [Fact]
        public void AnItemIsOneMoreComponentOfTheBom()
        {
            var rack = Example();
            BomBuildResult Build(params BomItemDocument[] items) => RackBomItems.Build(Id, rack.Name, Source(rack), PickTowerTestKit.Catalog, items, Registry());

            var plain = Build();
            Assert.Equal(PickTowerBom.Build(rack, PickTowerTestKit.Catalog).Components.Count, plain.Bom.Components.Count);

            var counted = Build(Item("=Rack.Frentes * N"));
            Assert.Null(counted.Error);
            Assert.Equal(34 * 3, Components(counted.Bom, SelectiveBomBuilder.Separador) - Components(plain.Bom, SelectiveBomBuilder.Separador));

            // Lote 14: an item of a piece the tower does not draw is one more line, of «Otras partidas»; one of a piece it draws, with its length,
            // joins that line and stays in its part.
            var added = Assert.Single(counted.Bom.Components, component => component.Calculated > 0);
            Assert.Equal((BomParts.Others, 34 * 3), (counted.Bom.PartOf(added), added.Calculated));
            Assert.Equal(plain.Bom.Parts.Append(BomParts.Others), counted.Bom.Parts);
            var separator = plain.Bom.Components.First(component => component.Category == SystemBomBuilder.Separator);
            var same = Item("=Rack.Frentes * N");
            same.PieceId = separator.ProfileId;
            same.Length = separator.Length;
            var joined = Assert.Single(Build(same).Bom.Components, component => component.Calculated > 0);
            Assert.Equal((BomParts.Structure, separator.Quantity + 34 * 3), (joined.Part, joined.Quantity));

            // A piece the tower draws in two parts, the larguero IN/OUT of its Push Back and of its Dinámico: the item cannot say which, so it is
            // its own line of «Otras partidas», the two of the parts stay as they were, and a second item of it joins the first one.
            var twice = plain.Bom.Components.Where(component => component.Category == SystemBomBuilder.InOutBeam)
                .GroupBy(ConsolidatedBomBuilder.KeyOf).First(group => group.Select(component => component.Part).Distinct().Count() > 1).ToList();
            BomItemDocument Of(BomComponent drawn, string formula)
            {
                var item = Item(formula);
                (item.PieceId, item.Length) = (drawn.ProfileId, drawn.Length);
                return item;
            }

            var both = Build(Of(twice[0], "=Rack.Frentes"), Of(twice[0], "=Rack.Frentes * N")).Bom;
            var own = Assert.Single(both.Components, component => component.Calculated > 0);
            Assert.Equal((BomParts.Others, 34 + 34 * 3, 34 + 34 * 3), (both.PartOf(own), own.Quantity, own.Calculated));
            Assert.Equal(twice.Select(component => (component.Part, component.Quantity)),
                both.Components.Where(component => component.Calculated == 0 && ConsolidatedBomBuilder.KeyOf(component) == ConsolidatedBomBuilder.KeyOf(twice[0])).Select(component => (component.Part, component.Quantity)));
        }

        // ------------------------------------------------------------------ what a write puts in the views

        [Fact]
        public void AWritePutsTheItemsInEveryViewAndWithoutThemTheTowerKeepsItsOwn()
        {
            var (rack, item) = (Example(), Item("=Rack.Niveles"));
            var views = Drawn(rack);
            PickTowerUpdatePlan Plan(RackBomItemsWrite items, List<RackEmbedDocument> of = null, PickTowerRack written = null, ProjectVariablesReadResult registry = null) =>
                PickTowerEditRules.PlanWrite(Id, written ?? rack, items, of ?? views, registry ?? Registry(), PickTowerTestKit.Catalog);

            var plan = Plan(new RackBomItemsWrite(null, new[] { item }));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(item.PieceId, Assert.Single(PickTowerDesign.Read(plan.DesignJson).BomItems).PieceId);

            // The insertion writes them too, and the read gives them to the page.
            var withItem = Drawn(rack, item);
            var read = PickTowerEditRules.AnswerForOpen(1, Id, withItem);
            Assert.Equal(item.PieceId, Assert.Single(read.BomItems).PieceId);

            // «Actualizar» of something else, and a change of the variables, keep them; an empty list takes them away.
            Assert.Single(PickTowerDesign.Read(Plan(null, withItem).DesignJson).BomItems);
            Assert.Single(PickTowerDesign.Read(PickTowerEditRules.PlanUpdate(Id, rack, withItem).DesignJson).BomItems);
            Assert.True(Plan(new RackBomItemsWrite(new[] { item }, Array.Empty<BomItemDocument>()), withItem) is { CanWrite: true } none
                        && (PickTowerDesign.Read(none.DesignJson).BomItems?.Count ?? 0) == 0);

            // A tower without items is written as before this lot.
            Assert.DoesNotContain("BomItems", Plan(null).DesignJson, StringComparison.Ordinal);
            Assert.DoesNotContain("BomItems", PickTowerDesign.JsonOf(rack), StringComparison.Ordinal);
        }

        [Fact]
        public void AWriteThatCannotGoChangesNothingAndSaysWhy()
        {
            var (rack, mine, theirs) = (Example(), Item("=N"), Item("=N * 2"));
            PickTowerUpdatePlan Plan(RackBomItemsWrite items, List<RackEmbedDocument> views, ProjectVariablesReadResult registry = null, PickTowerRack written = null) =>
                PickTowerEditRules.PlanWrite(Id, written ?? rack, items, views, registry ?? Registry(), PickTowerTestKit.Catalog);

            // The items of the drawing are not the ones the page opened.
            var moved = Plan(new RackBomItemsWrite(Array.Empty<BomItemDocument>(), new[] { mine }), Drawn(rack, theirs));
            Assert.False(moved.CanWrite);
            Assert.Contains("No se escribió nada.", moved.Reason, StringComparison.Ordinal);
            Assert.True(Plan(new RackBomItemsWrite(Array.Empty<BomItemDocument>(), new[] { mine }, Over: true), Drawn(rack, theirs)).CanWrite); // «Escribir encima»

            // A variable that is gone.
            var gone = Plan(new RackBomItemsWrite(null, new[] { mine }), Drawn(rack), Read(new ProjectVariablesDocument()));
            Assert.False(gone.CanWrite);

            // What the update refuses, it refuses first.
            Assert.Equal(PickTowerEditRules.NothingToWriteText, Plan(new RackBomItemsWrite(null, new[] { mine }), Drawn(rack), written: rack with { HeaderDepth = 1 }).Reason);
        }

        // ------------------------------------------------------------------ the table by post

        [Fact]
        public void TheTableHasTheLinesOfTheTowerAndCountsItsPieces()
        {
            var rack = Example();
            var plans = new PickTowerPlans(rack, PickTowerTestKit.Catalog);
            var table = PickTowerSafetyTable.Of(plans);

            Assert.Equal(35, table.Rows.Count);
            Assert.Equal(("P1", "extremo", "P2", "intermedio", "P35", "extremo"),
                (table.Rows[0].Post, table.Rows[0].Kind, table.Rows[1].Post, table.Rows[1].Kind, table.Rows[34].Post, table.Rows[34].Kind));
            int Of(string family) => plans.Safety.Pieces.Count(piece => piece.Family == family);
            Assert.Equal((Of(SelectiveSafetyDefaults.BotaType), Of(SelectiveSafetyDefaults.LateralType), Of(SelectiveSafetyDefaults.DesviadorType)),
                (table.Rows.Sum(row => row.Boots), table.Rows.Sum(row => row.SideGuards), table.Rows.Sum(row => row.Deflectors)));

            // The BOM counts the same boots and deflectors, and a pair of guides by bed.
            var safety = PickTowerBom.Build(rack, PickTowerTestKit.Catalog).Components.Where(component => component.Category == SelectiveBomBuilder.Safety).ToList();
            int InBom(string id) => safety.Where(component => component.ProfileId == id).Sum(component => component.Quantity);
            Assert.Equal((table.Rows.Sum(row => row.Boots), table.Rows.Sum(row => row.Deflectors), table.Rows.Sum(row => row.Guides)),
                (InBom("PROTECTOR_BOTA_H_3_16_18"), InBom("DESVIADOR_A_3"), InBom("GUIA_ENTRADA")));
            Assert.Equal(2 * PickTowerSafetyTable.GuideBeds(rack).Count, table.Rows.Sum(row => row.Guides));

            // The lines say the two sides apart, family by family.
            Assert.Equal(new[] { "Botas", "Protector lateral", "Desviadores", "Defensas de montacargas", "Guía de entrada" }, table.Lines.Select(line => line.Split(':')[0]));
            Assert.Contains(" en el lado A y ", table.Lines[0], StringComparison.Ordinal);

            // The line in the middle of two blank fronts does not exist, and one without safety counts nothing.
            var gap = rack with { Fronts = rack.Fronts.Select((front, i) => i is 2 or 3 ? front with { Use = PickTowerFrontUse.Blank } : front).ToList() };
            Assert.DoesNotContain("P4", PickTowerSafetyTable.Of(new PickTowerPlans(gap, PickTowerTestKit.Catalog)).Rows.Select(row => row.Post));
            var bare = PickTowerSafetyTable.Of(new PickTowerPlans(rack with { Safety = Array.Empty<SelectiveSafetySelection>() }, PickTowerTestKit.Catalog));
            Assert.Empty(bare.Lines);
            Assert.Equal(0, bare.Rows.Sum(row => row.Boots + row.SideGuards + row.Deflectors + row.Guides));
            Assert.Same(PickTowerSafetyTable.Empty, PickTowerSafetyTable.Of(null));
        }

        [Fact]
        public void TheLevelOfTheFloorHasItsNameAndOnlyTheLevelsThatAreWorkedTakeADeflector()
        {
            Assert.Equal(new[] { "Piso", "N1", "N2" }, Enumerable.Range(0, 3).Select(PickTowerSafetyRules.LevelText));

            // Nothing is worked at the floor of the aisle and its two neighbours without pallets.
            var rack = Example();
            foreach (var line in Enumerable.Range(0, 35))
                foreach (var level in Enumerable.Range(0, rack.LevelCount))
                    Assert.Equal(new[] { line, line + 1 }.Where(front => front is >= 1 and <= 34).Any(front => new[] { A, B }.Any(side =>
                            PickTowerLayout.EffectiveThrough(rack, front, level) != null || PickTowerLayout.EffectiveBed(rack, front, level, side) != PickTowerBed.Empty)),
                        PickTowerSafetyRules.TakesDeflector(rack, line, level));
        }
    }
}
