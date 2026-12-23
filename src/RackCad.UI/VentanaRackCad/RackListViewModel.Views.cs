using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-90 (V10): the views of a rack of the drawing by address, for «Solo las que faltan» of the panel «Insertar vista…». A kind of view
    /// («frontal») is not an address; the list gives the addresses only when it can vouch for them, and the panel never guesses.
    /// </summary>
    public sealed partial class RackListViewModel
    {
        /// <summary>
        /// The views of the rack the drawing has, by address, from the last reading of the list; null when they are not known: the list is
        /// not of <paramref name="session"/> (a draft of another drawing) or of the drawing presented now, the database of the drawing
        /// changed since the list was read (a list recalled or that may be out of date: a view may have been erased or placed since), the
        /// list does not have the rack, or some view of the rack could not be identified without doubt.
        /// </summary>
        public IReadOnlyList<RackViewAddress> ViewAddressesOf(SessionId? session, string rackId)
        {
            if (string.IsNullOrWhiteSpace(rackId) || !session.HasValue || !_session.HasValue) return null;
            if (session.Value != _session.Value || _listSession != _session || !UnchangedSinceRead()) return null;
            return _racks.FirstOrDefault(r => string.Equals(r.RackId, rackId, StringComparison.OrdinalIgnoreCase))?.ViewAddresses;
        }
    }
}
