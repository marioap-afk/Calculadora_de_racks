using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Systems.Shared
{
    /// <summary>
    /// I-95: the views of the drawing that the design of their rack no longer has (a fondo, a cut or a station that is gone), with the facts the
    /// redraw and RACKPROYECTAR decide with (<see cref="RackViewAvailabilityFacts"/>). It only says which ones; nothing here takes one out.
    /// </summary>
    public static class RackOrphanViews
    {
        public static IReadOnlyList<RackViewAddress> Of(IReadOnlyList<RackViewAddress> drawn, RackViewAvailabilityFacts facts)
        {
            if (drawn == null) throw new ArgumentNullException(nameof(drawn));
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return drawn.Where(view => !facts.Contains(view)).ToList();
        }
    }
}
