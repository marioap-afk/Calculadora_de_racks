using System.Collections.Generic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.Editor;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T7 cab (I-64, séptima tanda; the Owner on 2026-11-27: «Las dos»): a new cabecera of the RackCad window as the request of a new rack,
    /// the one the classic configurator opened from «Nuevo» hands to the dispatch of the menu (RACKNUEVO, <c>HeaderEditorModule</c>): its
    /// identity (given by the window), the cabecera (its name empty for the automatic name of I-60) and the views to insert, in this order.
    /// One opened from the library carries the project of its file (I-95, T7cab-S9), so the fields this build does not know reach the drawing,
    /// as the classic one opened from the library; any other has no source. The dispatch names the cabecera and places every view with the
    /// same batch as the classic configurator.
    /// </summary>
    public static class CabeceraDoorInsertion
    {
        public static RackInsertionRequest NewRackRequest(string rackId, RackFrameConfiguration cabecera, IReadOnlyList<RackViewAddress> views,
            string sourceDesignJson = null)
        {
            if (cabecera == null || views == null || views.Count == 0) return null;
            var request = new HeaderInsertionRequest(cabecera, RackLibrarySourceDesign.Read(sourceDesignJson, RackSystemKind.Selective), rackId, views[0]);
            request.SetViews(views);
            return request;
        }
    }
}
