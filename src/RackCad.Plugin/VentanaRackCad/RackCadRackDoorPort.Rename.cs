using System;
using System.Collections.Generic;
using RackCad.Application.VentanaRackCad;
using AcDocument = Autodesk.AutoCAD.ApplicationServices.Document;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// RACKRENOMBRAR and the RackCad window (I-81 §2.9), inside the command and for the session of its drawing, which is told by who creates the
    /// window. This file holds no AutoCAD transaction and no lock, and sends no command.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadRenamePort
    {
        public event Action<RackCadRenameAsk> UnwrittenAsked;

        public event Action<RackCadRenamed> RacksRenamed;

        /// <summary>The question for the session of that drawing; null when it has none.</summary>
        internal Func<AcDocument, IReadOnlyCollection<string>, RackCadRenameAsk> RenameAskOf { get; set; }

        /// <summary>Takes the new names of that drawing to what the host remembers of it, and gives them for its session; null when it has none.</summary>
        internal Func<AcDocument, IReadOnlyDictionary<string, string>, RackCadRenamed> RenamedIn { get; set; }

        /// <summary>
        /// The racks with work that is not in the drawing, each with its reason. Without a window there is none; a window that does not answer
        /// stops them all.
        /// </summary>
        internal static IReadOnlyDictionary<string, string> UnwrittenOf(AcDocument document, IReadOnlyCollection<string> rackIds)
        {
            var door = Current;
            if (door == null) return new Dictionary<string, string>();
            var ask = door.RenameAskOf?.Invoke(document, rackIds);
            if (ask == null) return RackCadRenameRules.Unknown(rackIds);
            Raise(() => door.UnwrittenAsked?.Invoke(ask));
            return RackCadRenameRules.Drafts(ask);
        }

        /// <summary>The racks have their new names in the drawing: what the window and its host remember of it says them too.</summary>
        internal static void SayRenamed(AcDocument document, IReadOnlyDictionary<string, string> names)
        {
            var door = Current;
            var renamed = door?.RenamedIn?.Invoke(document, names);
            if (renamed != null) Raise(() => door.RacksRenamed?.Invoke(renamed));
        }
    }
}
