using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The views «Insertar vista…» of the Selectivo editor of the window offers (I-64 A-14, line D, Selectivo E2, part P3), as «Insertar
    /// varias…» of the classic Selectivo editor lists them (<c>RackSelectiveWindow.InsertBatch_Click</c>): the frontals of each fondo, a lateral
    /// per post with a cut, the plan. I-78: a fondo has two frontals here, one per side; the classic editor keeps the left one.
    /// <para>
    /// T4 ins (DG-01, accepted by the Owner on 2026-11-26): they are chosen in the panel of the editor
    /// (<see cref="RackViewInsertPanelViewModel"/>), not in the classic dialog «Insertar varias vistas» as a modal of AutoCAD (the provisional
    /// P3-01). The window no longer shows that dialog; the classic editors keep it until they migrate.
    /// </para>
    /// </summary>
    public static class SelectiveViewChoice
    {
        /// <summary>The views for this Selectivo: two frontals per fondo (left and right), a lateral per post with a cut, the plan.</summary>
        /// <remarks>I-92 (V06): each lateral cut carries the fingerprint of the plan AutoCAD draws for it, so the panel groups the equal ones.</remarks>
        public static IReadOnlyList<RackViewInsertOption> Options(SelectiveRackSystem system, RackCatalog catalog)
            => RackCutSignatures.Attach(SelectiveDoorInsertion.ViewOptions(system, catalog)
                    .Select(option => new RackViewInsertOption(option.Label, option.Address)),
                system == null ? null : RackCutSignatures.Selective(system, catalog));
    }
}
