using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-90 (A-1 of the audit of parity A, V12): the answer of an insertion of the window that placed some of the views asked and not the
    /// others. Each view of an ID18 batch is placed on its own transaction (<c>RackViewBatchPlan</c>: «never treats the independent
    /// placements as one transaction»), so an Esc after the first point keeps the views already placed
    /// (PLACEMENT_CANCELLED_PARTIAL_BATCH). The answer says how many of the views asked were placed; it promises no rollback, because
    /// there is none.
    /// </summary>
    public static class RackViewInsertPartial
    {
        /// <summary>
        /// The answer with the sentence of a partial batch added when <paramref name="placed"/> is more than zero and less than
        /// <paramref name="requested"/>; otherwise the answer as it was (with none placed, the answers already say it was cancelled).
        /// </summary>
        public static RackDesignWritten Tell(RackDesignWritten answer, int requested, int placed)
        {
            if (answer == null || placed <= 0 || requested <= placed) return answer;
            var message = string.IsNullOrWhiteSpace(answer.Message) ? Text(requested, placed) : answer.Message.TrimEnd() + " " + Text(requested, placed);
            return answer with { Message = message };
        }

        /// <summary>«Se colocaron 1 de las 3 vistas pedidas: …».</summary>
        public static string Text(int requested, int placed)
            => "Se colocaron " + placed.ToString(CultureInfo.InvariantCulture) + " de las " + requested.ToString(CultureInfo.InvariantCulture)
               + " vistas pedidas: la colocación se canceló o se detuvo antes de las demás, que no se insertaron. Las ya colocadas se quedan en el dibujo, enlazadas al rack.";
    }

    /// <summary>
    /// I-90 (V10): the views of a rack the drawing has, by address, from the View and Section of each of its envelopes, with no guess.
    /// Only a decode that gives an address and is not coerced (<see cref="RackViewSyntaxDisposition.Coerced"/>) proves which view it is;
    /// a legacy or odd envelope says that a view exists, not which one. When any view of the rack cannot be identified, the whole rack is
    /// unknown (null): «Solo las que faltan» would otherwise hide a view the drawing may not have.
    /// </summary>
    public static class RackExistingViews
    {
        /// <summary>The addresses of the views, or null when one of them cannot be identified (or the system is not known).</summary>
        public static IReadOnlyList<RackViewAddress> Of(string kind, IEnumerable<(string View, int Section)> views)
        {
            if (views == null) return null;
            var addresses = new List<RackViewAddress>();
            foreach (var (view, section) in views)
            {
                var decoded = RackViewCodec.Decode(kind, view, section);
                if (!decoded.HasAddress || decoded.Disposition == RackViewSyntaxDisposition.Coerced) return null;
                if (!addresses.Contains(decoded.Address)) addresses.Add(decoded.Address);
            }

            return addresses;
        }
    }
}
