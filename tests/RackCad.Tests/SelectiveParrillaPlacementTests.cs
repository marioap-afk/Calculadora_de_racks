using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>Unit coverage for the pure PARRILLA (deck) placement service (I-22, E6): the deck-instance rule the
    /// frontal and lateral builders now share (bottom-left origin, one span param). The count rule stays in
    /// <see cref="SelectiveFrontalBuilder.ParrillaRow"/>.</summary>
    public class SelectiveParrillaPlacementTests
    {
        [Fact]
        public void Deck_OriginIsBottomLeft_WithTheGivenSpanParam()
        {
            var deck = SelectiveParrillaPlacement.Deck("PARRILLA", "PARRILLA_LATERAL", "LATERAL", footprintLeftX: 5.0, bottomY: 30.0, spanParam: SelectiveSafetyDefaults.ParrillaFondoParam, spanValue: 42.0);

            Assert.Equal(HeaderBlockRole.Safety, deck.Role);
            Assert.Equal("LATERAL", deck.View);
            Assert.Equal(5.0, deck.Insertion.X, 6);   // bottom-left, not centred
            Assert.Equal(30.0, deck.Insertion.Y, 6);
            Assert.False(deck.DynamicParameters.ContainsKey(SelectiveSafetyDefaults.ParrillaFrenteParam));
            Assert.Equal(42.0, deck.DynamicParameters[SelectiveSafetyDefaults.ParrillaFondoParam], 6);
        }

        [Fact]
        public void AppendRow_DistributesDecksAtBottomLeftCorners()
        {
            var target = new List<HeaderBlockInstance>();
            // span 136, 3 decks of 40 -> gap (136-120)/4 = 4; corners at 4, 48, 92.
            SelectiveParrillaPlacement.AppendRow(target, "PARRILLA", "B", "FRONTAL", anchorX: 0.0, span: 136.0, bottomY: 0.0, frente: 40.0, count: 3, frenteParam: SelectiveSafetyDefaults.ParrillaFrenteParam);

            Assert.Equal(3, target.Count);
            Assert.Equal(4.0, target[0].Insertion.X, 6);
            Assert.Equal(48.0, target[1].Insertion.X, 6);
            Assert.Equal(92.0, target[2].Insertion.X, 6);
            Assert.All(target, d => Assert.Equal(40.0, d.DynamicParameters[SelectiveSafetyDefaults.ParrillaFrenteParam], 6));
        }

        [Fact]
        public void AppendRow_ZeroOrNonPositive_DrawsNothing()
        {
            var target = new List<HeaderBlockInstance>();
            SelectiveParrillaPlacement.AppendRow(target, "PARRILLA", "B", "FRONTAL", 0.0, 100.0, 0.0, 40.0, count: 0, frenteParam: SelectiveSafetyDefaults.ParrillaFrenteParam);
            SelectiveParrillaPlacement.AppendRow(target, "PARRILLA", "B", "FRONTAL", 0.0, 100.0, 0.0, 0.0, count: 2, frenteParam: SelectiveSafetyDefaults.ParrillaFrenteParam);
            Assert.Empty(target);
        }

        // I-74 Lote 03 (P-L03-15): the cells of the plan where no deck fits, and the note of the panel with its own cut (4) and the one of a notice (6).
        [Fact]
        public void EmptyCells_SonLasEncendidasSinNingunaParrilla_YElTextoCortaAlMaximo()
        {
            SelectiveParrillaPlan.Cell Cell(int frente, int level, double span)
            {
                var cell = new SelectiveParrillaPlan.Cell(frente, level);
                cell.Rows.Add(new SelectiveParrillaPlan.LoadRow(0.0, span, 40.0, 2, false));
                return cell;
            }

            // Decks of 95: they fit in the 100 of F2 and in none of the 92 of the others; F1 level 1 is off.
            var cells = new List<SelectiveParrillaPlan.Cell> { Cell(0, 0, 92.0), Cell(0, 1, 92.0), Cell(0, 2, 92.0), Cell(1, 0, 100.0) };
            for (var level = 0; level < 5; level++) cells.Add(Cell(2, level, 92.0));
            var selection = new SelectiveSafetySelection { ParrillaFrente = 95.0 };
            selection.ParrillaOffCells.Add(new SelectiveGridCell { Frente = 0, Level = 0 });

            var empty = SelectiveParrillaPlan.EmptyCells(cells, selection);

            Assert.Equal(new[] { (0, 1), (0, 2), (2, 0), (2, 1), (2, 2), (2, 3), (2, 4) }, empty.Select(cell => (cell.Frente, cell.Level)));
            Assert.Equal("No cabe ninguna parrilla en F1 · larguero 2, F1 · larguero 3, F3 · larguero 1, F3 · larguero 2 y 3 más: ahí no se dibuja ninguna.",
                SelectiveParrillaPlan.EmptyText(empty));
            Assert.Equal("No cabe ninguna parrilla en F1 · larguero 2, F1 · larguero 3, F3 · larguero 1, F3 · larguero 2, F3 · larguero 3, F3 · larguero 4 y 1 más: ahí no se dibuja ninguna.",
                SelectiveParrillaPlan.EmptyText(empty, 6));
            Assert.Null(SelectiveParrillaPlan.EmptyText(SelectiveParrillaPlan.EmptyCells(cells, new SelectiveSafetySelection())));
            Assert.Empty(SelectiveParrillaPlan.EmptyCells(cells, null)); // no parrilla chosen: no cell is on
        }
    }
}
