using System;
using System.Collections.Generic;
using System.Globalization;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a change of the counts does to a Dinámico (I-74 Lote 15, ADR-0064 §2): «Cambia su estructura: pasa de 2 frentes a 3 frentes; F1 pasa de
    /// 3 niveles a 4 niveles.», with the same words as the Selectivo (<see cref="SelectiveStructureCounts"/>).
    /// </summary>
    internal static class DynamicStructureCounts
    {
        internal static string Notice(DynamicRackDesign before, DynamicRackDesign after)
        {
            if (before == null || after == null) return null;
            var changes = new List<string>();
            if (HeaderTypes.Change(before.HeaderConstruction, after.HeaderConstruction) is { } type) changes.Add(type); // I-74 Lote 18
            var (was, now) = (before.Fronts.Count, after.Fronts.Count);
            var (shrinks, grows) = (now < was, now > was);
            if (was != now) changes.Add("pasa de " + SelectiveStructureCounts.Count(was, "frente", "frentes") + " a " + SelectiveStructureCounts.Count(now, "frente", "frentes"));
            for (var front = 0; front < Math.Min(was, now); front++)
            {
                Add(front, DynamicLinkedProperties.Levels, "nivel", "niveles");
                Add(front, DynamicLinkedProperties.Lanes, "carril", "carriles");
                Add(front, DynamicLinkedProperties.PalletsDeep, "tarima de fondo", "tarimas de fondo");
            }

            return changes.Count == 0 ? null : SelectiveStructureCounts.Notice(changes, shrinks, grows);

            void Add(int front, PropertyId count, string one, string many)
            {
                DynamicLinkedProperties.TryGet(SelectivePlace.DynamicFront(front).Of(count), out var row);
                var (from, to) = ((int)row.Read(before), (int)row.Read(after));
                if (from == to) return;
                (shrinks, grows) = (shrinks || to < from, grows || to > from);
                changes.Add("F" + (front + 1).ToString(CultureInfo.InvariantCulture) + " pasa de " + SelectiveStructureCounts.Count(from, one, many) + " a "
                            + SelectiveStructureCounts.Count(to, one, many));
            }
        }
    }
}
