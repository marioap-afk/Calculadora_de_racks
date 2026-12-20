using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Workspace;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// RACKRENOMBRAR asks the RackCad window which of those racks have work that is not written in the drawing (I-81 §2.9): renaming them would
    /// make the window write an old name, or lose the work. The window answers during the call, from its memory and without reading the drawing.
    /// </summary>
    public sealed class RackCadRenameAsk
    {
        public RackCadRenameAsk(SessionId session, IReadOnlyCollection<string> rackIds)
        {
            Session = session;
            RackIds = rackIds ?? throw new ArgumentNullException(nameof(rackIds));
        }

        /// <summary>The drawing of the command: the same RackId in another drawing is another rack.</summary>
        public SessionId Session { get; }

        public IReadOnlyCollection<string> RackIds { get; }

        /// <summary>Set by the window: the state of the work of each rack that has some, in its words. It stays null when nobody answered.</summary>
        public IReadOnlyDictionary<string, string> Unwritten { get; set; }
    }

    /// <summary>The names the racks of a drawing have since RACKRENOMBRAR wrote them, by RackId without looking at the case.</summary>
    public sealed record RackCadRenamed(SessionId Session, IReadOnlyDictionary<string, string> Names);

    /// <summary>The door of the RackCad window to RACKRENOMBRAR (I-81).</summary>
    public interface IRackCadRenamePort : IRackCadRackDoorPort
    {
        event Action<RackCadRenameAsk> UnwrittenAsked;

        event Action<RackCadRenamed> RacksRenamed;
    }

    /// <summary>What an answer of the window means to rename (I-81 §2.9).</summary>
    public static class RackCadRenameRules
    {
        /// <summary>Not knowing is not a permission: without an answer no rack can be renamed.</summary>
        public const string UnknownText = "No se pudo preguntar a la ventana RackCad si tiene trabajo sin escribir.";

        /// <summary>The reason of each rack that cannot be renamed now, by RackId.</summary>
        public static IReadOnlyDictionary<string, string> Drafts(RackCadRenameAsk ask)
        {
            if (ask == null) throw new ArgumentNullException(nameof(ask));
            return ask.Unwritten == null
                ? Unknown(ask.RackIds)
                : ask.Unwritten.ToDictionary(
                    work => work.Key, work => "La ventana RackCad tiene trabajo sin escribir en este rack (" + work.Value + "). Escríbelo con «Actualizar» o descártalo.", StringComparer.OrdinalIgnoreCase);
        }

        public static IReadOnlyDictionary<string, string> Unknown(IEnumerable<string> rackIds)
            => rackIds.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(rackId => rackId, _ => UnknownText, StringComparer.OrdinalIgnoreCase);
    }
}
