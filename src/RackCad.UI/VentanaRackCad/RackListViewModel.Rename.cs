using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>RACKRENOMBRAR and the list of racks (I-81 §2.9): the work of a rack that is not written, and its new name without reading again.</summary>
    public sealed partial class RackListViewModel
    {
        /// <summary>
        /// The work of those racks that is not in the drawing, in the words of its state; a rack without any is not here. Both places are asked, the
        /// editors of the window and the one of the panel: the list shows only the first one that has the rack. A state that is not known counts as
        /// work.
        /// </summary>
        internal IReadOnlyDictionary<string, string> UnwrittenWorkOf(SessionId session, IReadOnlyCollection<string> rackIds)
        {
            // The panel keeps its work under the RackId as it was written in the view it was opened from, and two views of a rack may differ in the case.
            var risk = PanelRiskOf(session);
            var atRisk = risk?.ToLookup(rackId => rackId, StringComparer.OrdinalIgnoreCase);
            var unwritten = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rackId in rackIds)
            {
                var own = _windowState?.Invoke(session, rackId);
                var work = own is { Changed: true } ? own.Value.Text
                    : atRisk == null ? UnknownText
                    : new[] { rackId }.Concat(atRisk[rackId]).Select(written => PanelWorkOf(session, written)).FirstOrDefault(text => text != null)
                      ?? (atRisk.Contains(rackId) ? "Borrador sin escribir" : null); // a text that was typed and not confirmed is work too
                if (work != null) unwritten[rackId] = work;
            }

            return unwritten;
        }

        private string PanelWorkOf(SessionId session, string rackId)
        {
            var panel = PanelStateOf(session, rackId);
            return panel.Changed || panel.Kind == UnknownKind ? panel.Text : null;
        }

        // The racks with work in the panel that would be lost, or null when it cannot say.
        private IReadOnlyCollection<string> PanelRiskOf(SessionId session)
        {
            if (_pilotEdit == null) return Array.Empty<string>();
            try
            {
                var risk = _pilotEdit.GetRacksAtRisk(new WorkspaceRequest(session));
                return risk.IsKnown ? risk.RackIds.Concat(risk.UncertainRackIds).ToList() : null;
            }
            catch (Exception)
            {
                return null;
            }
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
