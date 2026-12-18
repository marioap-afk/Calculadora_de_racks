using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The larguero the rack PROPOSES when its type of cabecera changes (I-72 A-7; decisions §20 and the scope of A-6: «el
    /// predeterminado se aplica a niveles que heredan el perfil; una elección manual se valida»). Since A-8 a rack has ONE cabecera
    /// type, so the proposal is of the whole rack: there is no front with one structural end and one formed end.
    /// <para>
    /// The cells of this editor always name their larguero, so «inherits» is read here as «still holds the default of the type the rack
    /// had»: when the rack becomes structural those cells take the larguero of troquel redondo, and when it goes back to formed the cells
    /// that still hold that larguero go back to the default of the formed rack. A larguero chosen by hand is never touched:
    /// <see cref="SelectiveStructuralBeams"/> says whether it connects, and the output waits with its reason. The change is a change of
    /// the draft, seen in the matrix like any other; nothing is replaced when the rack is resolved or written.
    /// </para>
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        // The type of cabecera the last proposal looked at (the load, or the last recomposition that ran).
        private FrameConstruction _proposedFor = FrameConstruction.Formed;

        /// <summary>The larguero of a fresh cell of a formed rack: the first of the list, as the classic editor.</summary>
        private string FormedDefaultBeamId => BeamChoices.FirstOrDefault()?.Id?.Trim();

        /// <summary>The larguero a structural rack proposes; null when the catalog does not have it, or it does not bolt there.</summary>
        private string StructuralDefaultBeamId
        {
            get
            {
                var id = SelectiveStructuralBeams.DefaultBeamId;
                var beam = BeamChoices.FirstOrDefault(b => string.Equals(b.Id?.Trim(), id, StringComparison.OrdinalIgnoreCase));
                return beam != null && SelectiveStructuralBeams.Connects(Catalog, id) ? beam.Id.Trim() : null;
            }
        }

        // A fresh cell takes the default of the type of the RACK: a level added to a structural rack is born with the larguero that bolts.
        private void SyncDefaultBeam()
            => _state.DefaultBeamId = HeaderConstruction == FrameConstruction.StructuralBolted
                ? StructuralDefaultBeamId ?? FormedDefaultBeamId
                : FormedDefaultBeamId;

        /// <summary>
        /// Applies the proposal when the type of the rack changed since the last look, and returns the type it looked at now. The caller
        /// keeps it only when the recomposition runs, so a refused change proposes again the next time.
        /// </summary>
        private FrameConstruction ProposeBeams()
        {
            Commit();
            SyncDefaultBeam();
            var now = HeaderConstruction;
            var formed = FormedDefaultBeamId;
            var structural = StructuralDefaultBeamId;
            if (now == _proposedFor || formed == null || structural == null || SelectiveStructuralBeams.Connects(Catalog, formed)) return now;

            var from = now == FrameConstruction.StructuralBolted ? formed : structural;
            var to = now == FrameConstruction.StructuralBolted ? structural : formed;
            var allowed = BeamPeraltes(to);
            var changed = false;
            for (var fondo = 0; fondo < FondoCount; fondo++)
            {
                var count = FrontCount(fondo);
                for (var front = 0; front < count; front++)
                {
                    for (var level = 0; ; level++)
                    {
                        var cell = _state.CellAt(new SelectiveCellAddress(fondo, front, level));
                        if (cell == null) break;
                        // I-74 Lote 07 (revisión única, hallazgo 2): a cell whose larguero its variable governs is never touched here.
                        if (IsLinked(SelectivePlace.Cell(fondo, front, level).Of(SelectiveChoiceProperties.Beam))) continue;
                        // I-74 Lote 13 (revisión independiente, hallazgo 3): nor one whose peralte its variable governs, when the larguero it
                        // would take does not admit it.
                        if (IsLinked(SelectivePlace.Cell(fondo, front, level).Of(SelectiveElementMeasures.BeamPeralte))
                            && string.Equals(cell.BeamId?.Trim(), from, StringComparison.OrdinalIgnoreCase)
                            && allowed.Count > 0 && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte))) continue;
                        // I-74 Lote 18 (revisión independiente, hallazgo 5): nor one whose back larguero its variable governs, when the two
                        // would not hold together: its front one waits for that variable, and the output says which does not bolt.
                        var backLinked = IsLinked(SelectivePlace.Cell(fondo, front, level).Of(SelectiveChoiceProperties.BackBeam));
                        if (backLinked && BackBeamRefusal(SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId), to, TakenPeralte(cell.BeamPeralte, allowed)) != null) continue;
                        // I-75: a back larguero that is the old default follows it too (a blank one already follows the front).
                        var touched = false;
                        if (!backLinked && string.Equals(cell.BackBeamId?.Trim(), from, StringComparison.OrdinalIgnoreCase))
                        {
                            cell.BackBeamId = to;
                            touched = true;
                        }

                        if (string.Equals(cell.BeamId?.Trim(), from, StringComparison.OrdinalIgnoreCase))
                        {
                            cell.BeamId = to;
                            cell.BeamPeralte = TakenPeralte(cell.BeamPeralte, allowed);
                            touched = true;
                        }

                        if (!touched) continue;
                        changed = true;

                        // I-75: what the change left behind holds the rule of the back larguero: the front one itself is «igual que el
                        // delantero», and one that no longer holds with the front one (peralte, ménsula) goes back to it.
                        if (!backLinked && cell.BackBeamId != null
                            && (string.Equals(cell.BackBeamId.Trim(), cell.BeamId?.Trim(), StringComparison.OrdinalIgnoreCase)
                                || BackBeamRefusal(cell.BackBeamId, cell.BeamId, cell.BeamPeralte) != null))
                        {
                            cell.BackBeamId = null;
                        }
                    }
                }
            }

            if (changed) Commit();
            return now;
        }

        // The peralte a cell takes with a larguero that admits those: its own one, else the first.
        private static double TakenPeralte(double peralte, IReadOnlyList<double> allowed)
            => allowed.Count == 0 || allowed.Any(p => Shown(p) == Shown(peralte)) ? peralte : allowed[0];
    }
}
