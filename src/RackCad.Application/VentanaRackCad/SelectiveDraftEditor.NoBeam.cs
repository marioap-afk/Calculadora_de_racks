using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-78: «Ninguno» in the lists «Larguero» and «Larguero trasero» of the cells, which is how a level gets its larguero on one side only
    /// (<see cref="SelectiveBeamSides"/>). What each list shows is what that side carries, so choosing in one never changes the other.
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        /// <summary>Why «Ninguno» was not written: the other side of a cell already says «Ninguno», and a level with no larguero is not a level.</summary>
        public const string NoBeamAtAllText = "El otro lado ya dice «Ninguno», y un nivel necesita larguero en al menos un lado. "
            + "Si no lo quieres, baja los niveles del frente. No se aplicó nada.";

        /// <summary>
        /// The front larguero of those cells, from their list. A cell that had «Ninguno» there gets it, and its back one stays the one it showed;
        /// the others take it as <see cref="SetBeam"/> writes it.
        /// </summary>
        public SelectiveDraftEdit SetFrontBeam(IEnumerable<SelectiveMatrixPosition> cells, string beamId)
        {
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var governed = GovernedSides(chosen, cell => cell.BeamSides == SelectiveBeamSides.Back);
            return governed > 0 ? SelectiveDraftEdit.Refuse(BeamSidesLinkedText(governed)) : WriteBeam(chosen, beamId, givesTheFront: true);
        }

        /// <summary>«Ninguno» in front: those cells keep only their back larguero, the one the list «Larguero trasero» showed.</summary>
        public SelectiveDraftEdit RemoveFrontBeam(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var linked = GovernedBeams(chosen);
            if (linked > 0) return SelectiveDraftEdit.Refuse(BeamLinkedText(linked));
            var governed = GovernedSides(chosen, cell => cell.BeamSides != SelectiveBeamSides.Back);
            if (governed > 0) return SelectiveDraftEdit.Refuse(BeamSidesLinkedText(governed));
            var linkedBacks = LinkedBackCells(chosen);
            return WriteCells(
                chosen,
                cell => cell.BeamSides == SelectiveBeamSides.Front ? NoBeamAtAllText : null,
                cell =>
                {
                    cell.BeamSides = SelectiveBeamSides.Back;

                    // The back larguero is now the only one of the level, so it is the one that gives its peralte and its ménsula; it shares both
                    // with the front one (SelectiveBackBeam), and nothing of the drawing moves. Not one its variable gives: it is kept where it is.
                    if (linkedBacks.Contains(cell) || SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId) is not { } back) return;
                    if (BackBeamRefusal(back, cell.BeamId, cell.BeamPeralte) == null) cell.BeamId = back;
                    cell.BackBeamId = null;
                },
                HasLarguero);
        }

        /// <summary>«Ninguno» behind: those cells keep only their front larguero.</summary>
        public SelectiveDraftEdit RemoveBackBeam(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var linked = GovernedBackBeams(chosen);
            if (linked > 0) return SelectiveDraftEdit.Refuse(BackBeamLinkedText(linked));
            var governed = GovernedSides(chosen, cell => cell.BeamSides != SelectiveBeamSides.Front);
            if (governed > 0) return SelectiveDraftEdit.Refuse(BeamSidesLinkedText(governed));
            return WriteCells(
                chosen,
                cell => cell.BeamSides == SelectiveBeamSides.Back ? NoBeamAtAllText : null,
                cell =>
                {
                    cell.BeamSides = SelectiveBeamSides.Front;
                    cell.BackBeamId = null; // «Ninguno» replaces what the list said; one that is not drawn must not limit the peralte
                },
                HasLarguero);
        }

        // How many cells of those positions that «changes» picks have their sides governed by a variable: the lists do not write those.
        private int GovernedSides(IReadOnlyList<SelectiveMatrixPosition> positions, Func<SelectiveEditorCell, bool> changes)
            => positions.Count == 0 || !LinkedContext.Properties.TryGetRow(SelectiveChoiceProperties.BeamSides, out _)
                ? 0
                : LinkedCells(positions, SelectiveChoiceProperties.BeamSides).Count(changes);
    }
}
