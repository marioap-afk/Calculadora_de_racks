using System.Collections.Generic;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a change of variables does to the structure of a picking tower (I-79 Lote 8), with the words of the other systems
    /// (<see cref="SelectiveStructureCounts"/>): its fronts, its headers, its central tunnel and their type.
    /// </summary>
    internal static class PickTowerStructureCounts
    {
        internal static string Notice(PickTowerRack before, PickTowerRack after)
        {
            if (before == null || after == null) return null;
            var changes = new List<string>();
            Add(before.Fronts.Count, after.Fronts.Count, "frente", "frentes", string.Empty);
            Add(before.HeadersA, after.HeadersA, "cabecera", "cabeceras", " en el lado A");
            Add(before.HeadersB, after.HeadersB, "cabecera", "cabeceras", " en el lado B");
            if (before.HasTunnel != after.HasTunnel) changes.Add(after.HasTunnel ? "lleva túnel central" : "pierde el túnel central");
            if (before.Construction != after.Construction)
                changes.Add("la cabecera pasa de «" + HeaderTypes.Label(before.Construction) + "» a «" + HeaderTypes.Label(after.Construction) + "»");
            return changes.Count == 0 ? null
                : "Cambia su estructura: " + string.Join("; ", changes) + "."
                  + (after.Fronts.Count < before.Fronts.Count ? " Los frentes que se quitan se van con sus vínculos." : string.Empty)
                  + (after.Fronts.Count > before.Fronts.Count ? " Los frentes nuevos son como el último con tarimas." : string.Empty);

            void Add(int from, int to, string one, string many, string where)
            {
                if (from != to) changes.Add("pasa de " + SelectiveStructureCounts.Count(from, one, many) + " a " + SelectiveStructureCounts.Count(to, one, many) + where);
            }
        }
    }
}
