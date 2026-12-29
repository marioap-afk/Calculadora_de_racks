using System;
using System.Collections.Generic;
using System.Globalization;

namespace RackCad.Application.Layout
{
    /// <summary>
    /// Which planta is the original of RACKLAYOUT and RACKRELLENAR when its rack has several: the copies keep the layer, the elevation and the
    /// turn of THAT one, so none is taken by chance. The page «Almacén» has its own rule: with
    /// another view selected it keeps the planta it had already read.
    /// </summary>
    public static class WarehouseOriginal
    {
        /// <summary>The place in <paramref name="plantas"/> of the one that was picked, or of the only one; -1 when it has to be asked.</summary>
        public static int Choose<T>(IReadOnlyList<T> plantas, T picked)
        {
            if (plantas == null) throw new ArgumentNullException(nameof(plantas));
            for (var i = 0; i < plantas.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(plantas[i], picked)) return i;
            }

            return plantas.Count == 1 ? 0 : -1;
        }

        public static string SeveralText(int plantas)
            => "el rack tiene " + plantas.ToString(CultureInfo.InvariantCulture) + " plantas en el dibujo. Repite la orden y selecciona la planta que sirve de original: las copias toman su capa, su elevación y su giro.";
    }
}
