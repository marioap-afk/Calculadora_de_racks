using System;
using System.Collections.Generic;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// RACKRENOMBRAR and the window (I-81 §2.9): it says which racks have work that is not written, and it shows the new names when the command
    /// wrote them. The editors that are open and clean are marked as out of date by the rule of any other command (.DrawingChange.cs).
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        // Called once by the constructor.
        private void WireRename()
        {
            if (_door is not IRackCadRenamePort door) return;
            door.UnwrittenAsked += OnUnwrittenAsked;
            door.RacksRenamed += OnRacksRenamed;
        }

        // It is not contained here: an answer that fails has to reach the command as no answer, and the door does not let it go further.
        private void OnUnwrittenAsked(RackCadRenameAsk ask)
        {
            var unwritten = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rackId in ask.RackIds)
            {
                var work = RackList.UnwrittenWorkOf(ask.Session, rackId);
                if (work != null) unwritten[rackId] = work;
            }

            ask.Unwritten = unwritten;
        }

        private void OnRacksRenamed(RackCadRenamed renamed)
            => Contained(() =>
            {
                RackList.Rename(renamed.Session, renamed.Names);
                Panel.Browser.Rename(renamed.Session, renamed.Names);
            });
    }
}
