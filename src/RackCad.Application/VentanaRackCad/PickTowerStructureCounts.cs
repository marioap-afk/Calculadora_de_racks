using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a change of variables does to the structure of a picking tower (I-79 Lote 8), with the words of the other systems
    /// (<see cref="SelectiveStructureCounts"/>): its fronts, its headers, its central tunnel, their type and their post, and the floors of its aisles.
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
            if (before.PostId != after.PostId) changes.Add("el poste pasa a " + (after.PostId == null ? "ser el de siempre" : "«" + after.PostId + "»"));
            // Lote 15: a reinforced derived post is two posts, and with formed headers two base plates.
            if (before.DerivedPostReinforced != after.DerivedPostReinforced && HasDerivedPosts(after))
                changes.Add(after.DerivedPostReinforced ? "sus postes derivados van reforzados" : "sus postes derivados van sin reforzar");
            if (HasFloor(before) != HasFloor(after)) changes.Add(HasFloor(after) ? "lleva piso en los pasillos" : "pierde el piso de los pasillos");
            return changes.Count == 0 ? null
                : "Cambia su estructura: " + string.Join("; ", changes) + "."
                  + (after.Fronts.Count < before.Fronts.Count ? " Los frentes que se quitan se van con sus vínculos." : string.Empty)
                  + (after.Fronts.Count > before.Fronts.Count ? " Los frentes nuevos son como el último con tarimas." : string.Empty);

            // Where two separators meet with no header between them, as over a tunnel.
            static bool HasDerivedPosts(PickTowerRack rack) => PickTowerLayout.Of(rack).PostsOf(0).Any(post => post.IsLoose);

            // An aisle with no load level has no floor, whatever is written.
            static bool HasFloor(PickTowerRack rack) => Enumerable.Range(1, rack.Fronts.Count).Any(front => Enumerable.Range(1, Math.Max(0, rack.LevelCount - 1)).Any(level => rack.HasFloorAt(front, level)));

            void Add(int from, int to, string one, string many, string where)
            {
                if (from != to) changes.Add("pasa de " + SelectiveStructureCounts.Count(from, one, many) + " a " + SelectiveStructureCounts.Count(to, one, many) + where);
            }
        }
    }
}
