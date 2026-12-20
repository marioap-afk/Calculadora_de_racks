using System;
using System.Collections.Generic;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>RACKRENOMBRAR and the list of racks (I-81 §2.9): the work of a rack that is not written, and its new name without reading again.</summary>
    public sealed partial class RackListViewModel
    {
        /// <summary>
        /// The state of the work of a rack that is not in the drawing, or null when it has none. Both places are asked, the editors of the window and
        /// the one of the panel: the list shows only the first one that has the rack. A state that is not known counts as work.
        /// </summary>
        internal string UnwrittenWorkOf(SessionId session, string rackId)
        {
            var own = _windowState?.Invoke(session, rackId);
            if (own is { Changed: true }) return own.Value.Text;
            var panel = PanelStateOf(session, rackId);
            return panel.Changed || panel.Kind == UnknownKind ? panel.Text : null;
        }

        /// <summary>The names change in the list of that drawing, also in the one remembered while another is shown. Nothing is read.</summary>
        internal void Rename(SessionId session, IReadOnlyDictionary<string, string> names)
        {
            for (var i = 0; i < _remembered.Count; i++)
            {
                if (_remembered[i].Session == session) _remembered[i] = (session, BrowserRackList.Renamed(_remembered[i].Racks, names));
            }

            if (_listSession != session) return;
            _racks = BrowserRackList.Renamed(_racks, names);
            Rebuild();
        }
    }
}
