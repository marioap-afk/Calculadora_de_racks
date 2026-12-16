using System;
using System.Collections.Generic;
using System.Globalization;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a change of the counts does to a Push Back (I-74 Lote 17, ADR-0064 §2), with the words of the Selectivo and of the Dinámico
    /// (<see cref="SelectiveStructureCounts"/>): its two ways, its fronts and, in each side, what each front is made of.
    /// </summary>
    internal static class PushBackStructureCounts
    {
        internal static string Notice(PushBackDesign before, PushBackDesign after)
        {
            if (before?.Structure == null || after?.Structure == null) return null;
            var changes = new List<string>();
            var (shrinks, grows) = (false, false);
            if (HeaderTypes.Change(before.Structure.HeaderConstruction, after.Structure.HeaderConstruction) is { } type) changes.Add(type); // I-74 Lote 18
            if (before.IsComposite != after.IsComposite)
            {
                (shrinks, grows) = (before.IsComposite, after.IsComposite);
                changes.Add(after.IsComposite ? "pasa a ser de dos sentidos, con un lado B" : "deja de ser de dos sentidos y pierde el lado B");
            }

            var (was, now) = (Fronts(before), Fronts(after));
            if (was != now)
            {
                (shrinks, grows) = (shrinks || now < was, grows || now > was);
                changes.Add("pasa de " + SelectiveStructureCounts.Count(was, "frente", "frentes") + " a " + SelectiveStructureCounts.Count(now, "frente", "frentes"));
            }

            foreach (var side in before.IsComposite && after.IsComposite ? new[] { PushBackSide.A, PushBackSide.B } : new[] { PushBackSide.A })
            {
                for (var front = 0; front < Math.Min(was, now); front++)
                {
                    if (Of(before, side, front) is not { } from || Of(after, side, front) is not { } to) continue;
                    var name = "F" + (front + 1).ToString(CultureInfo.InvariantCulture) + (side == PushBackSide.B ? " del lado B" : string.Empty);
                    if (from.Active != to.Active)
                    {
                        if (from.Active) shrinks = true; // a front that comes back brings what it had
                        changes.Add(name + (to.Active ? " deja de estar en blanco" : " queda en blanco"));
                    }

                    Add(name, from.Levels, to.Levels, "nivel", "niveles");
                    Add(name, from.Lanes, to.Lanes, "carril", "carriles");
                    Add(name, from.PalletsDeep, to.PalletsDeep, "posición de fondo", "posiciones de fondo");
                }
            }

            return changes.Count == 0 ? null : SelectiveStructureCounts.Notice(changes, shrinks, grows);

            void Add(string name, int from, int to, string one, string many)
            {
                if (from == to) return;
                (shrinks, grows) = (shrinks || to < from, grows || to > from);
                changes.Add(name + " pasa de " + SelectiveStructureCounts.Count(from, one, many) + " a " + SelectiveStructureCounts.Count(to, one, many));
            }
        }

        private static int Fronts(PushBackDesign design) => Math.Max(design.Structure.Fronts.Count, design.IsComposite ? design.SideB.Fronts.Count : 0);

        // A front as the design has it; the fondo a level takes when it has none of its own is in the configuration of the side (I-41).
        private static (bool Active, int Levels, int Lanes, int PalletsDeep)? Of(PushBackDesign design, PushBackSide side, int index)
        {
            var sideB = side == PushBackSide.B;
            IList<DynamicRackFrontDesign> fronts = sideB ? design.SideB.Fronts : design.Structure.Fronts;
            if (index >= fronts.Count || fronts[index] is not { } front) return null;
            var absent = design.IsComposite && (sideB ? design.CompositeOrDefault().IsSlotAbsentInB(index) : design.CompositeOrDefault().IsSlotAbsentInA(index));
            return (front.IsActive && !absent, front.LoadLevels ?? (sideB ? design.SideB.LoadLevels : design.Structure.LoadLevels), front.PalletCount,
                (sideB ? design.SideB.FrontConfig(index) : design.FrontConfig(index))?.DefaultPalletsDeep ?? front.PalletsDeep ?? design.Structure.PalletsDeep);
        }
    }
}
