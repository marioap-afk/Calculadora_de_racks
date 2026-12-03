using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The larguero a front PROPOSES when the type of its ends changes (I-72 A-7; decisions §20 and the scope of A-6: «el
    /// predeterminado se aplica a niveles que heredan el perfil; una elección manual se valida»).
    /// <para>
    /// The cells of this editor always name their larguero, so «inherits» is read here as «still holds the default of the type the front
    /// had»: when a front gains its first structural end those cells take the larguero of troquel redondo, and when it loses the last one
    /// the cells that still hold that larguero go back to the default of the formed front. A larguero chosen by hand is never touched:
    /// <see cref="SelectiveStructuralBeams"/> says whether it connects, and the output waits with its reason. The change is a change of
    /// the draft, seen in the matrix like any other; nothing is replaced when the rack is resolved or written.
    /// </para>
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        // The fronts that had a structural end in the state the last proposal looked at (the load, or the last recomposition that ran).
        private HashSet<(int Fondo, int Front)> _structuralFronts = new HashSet<(int Fondo, int Front)>();

        /// <summary>The larguero of a fresh cell of a formed front: the first of the list, as the classic editor.</summary>
        private string FormedDefaultBeamId => BeamChoices.FirstOrDefault()?.Id?.Trim();

        /// <summary>The larguero a front with a structural end proposes; null when the catalog does not have it, or it does not bolt there.</summary>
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

        private bool StructuralEnd(int fondo, int post)
            => (_state.CabeceraAt(fondo, post)?.Construction ?? HeaderConstruction) == FrameConstruction.StructuralBolted;

        private HashSet<(int Fondo, int Front)> StructuralFronts()
        {
            var fronts = new HashSet<(int Fondo, int Front)>();
            for (var fondo = 0; fondo < FondoCount; fondo++)
            {
                var count = FrontCount(fondo);
                for (var front = 0; front < count; front++)
                {
                    if (StructuralEnd(fondo, front) || StructuralEnd(fondo, front + 1)) fronts.Add((fondo, front));
                }
            }

            return fronts;
        }

        /// <summary>
        /// Applies the proposal to the fronts whose ends changed type since the last look, and returns the fronts that have a structural end
        /// now. The caller keeps them only when the recomposition runs, so a refused change proposes again the next time.
        /// </summary>
        private HashSet<(int Fondo, int Front)> ProposeBeams()
        {
            Commit();
            SyncDefaultBeam();
            var now = StructuralFronts();
            var formed = FormedDefaultBeamId;
            var structural = StructuralDefaultBeamId;
            if (formed == null || structural == null || SelectiveStructuralBeams.Connects(Catalog, formed)) return now;

            var changed = false;
            for (var fondo = 0; fondo < FondoCount; fondo++)
            {
                var count = FrontCount(fondo);
                for (var front = 0; front < count; front++)
                {
                    var has = now.Contains((fondo, front));
                    if (has == _structuralFronts.Contains((fondo, front))) continue;

                    var from = has ? formed : structural;
                    var to = has ? structural : formed;
                    var allowed = BeamPeraltes(to);
                    for (var level = 0; ; level++)
                    {
                        var cell = _state.CellAt(new SelectiveCellAddress(fondo, front, level));
                        if (cell == null) break;
                        if (!string.Equals(cell.BeamId?.Trim(), from, StringComparison.OrdinalIgnoreCase)) continue;

                        cell.BeamId = to;
                        if (allowed.Count > 0 && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte))) cell.BeamPeralte = allowed[0];
                        changed = true;
                    }
                }
            }

            if (changed) Commit();
            return now;
        }
    }
}
