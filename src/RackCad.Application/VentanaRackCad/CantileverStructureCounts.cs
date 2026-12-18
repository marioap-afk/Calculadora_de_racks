using System.Collections.Generic;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a change of variables does to the structure of a Cantilever (I-74 Lote 20), with the words of the other systems
    /// (<see cref="SelectiveStructureCounts"/>): its stations, its levels and its faces.
    /// </summary>
    internal static class CantileverStructureCounts
    {
        internal static string Notice(CantileverLineDesign before, CantileverLineDesign after)
        {
            if (before == null || after == null) return null;
            var changes = new List<string>();
            var (shrinks, grows) = (false, false);
            Add(before.StationCount, after.StationCount, "estación", "estaciones");
            var (was, now) = (before.StationTopology ?? new CantileverLineStationTopologyDesign(), after.StationTopology ?? new CantileverLineStationTopologyDesign());
            Add(was.LevelCount, now.LevelCount, "nivel", "niveles");
            if (was.FaceMode != now.FaceMode)
            {
                var twoFaces = now.FaceMode == CantileverStationFaceMode.Double;
                (shrinks, grows) = (shrinks || !twoFaces, grows || twoFaces);
                changes.Add(twoFaces ? "pasa a ser de doble cara" : "deja de ser de doble cara y pierde los brazos de un lado");
            }
            else if (was.FaceMode == CantileverStationFaceMode.Single && was.SingleSide != now.SingleSide)
            {
                (shrinks, grows) = (true, true);
                changes.Add("sus brazos pasan del lado " + CantileverDraftEditor.SideLabel(was.SingleSide) + " al " + CantileverDraftEditor.SideLabel(now.SingleSide));
            }

            return changes.Count == 0 ? null
                : "Cambia su estructura: " + string.Join("; ", changes) + "."
                  + (shrinks ? " Lo que se quita se va con sus vínculos y con sus vistas colocadas." : string.Empty)
                  + (grows ? " Los brazos nuevos son el brazo por omisión." : string.Empty);

            void Add(int from, int to, string one, string many)
            {
                if (from == to) return;
                (shrinks, grows) = (shrinks || to < from, grows || to > from);
                changes.Add("pasa de " + SelectiveStructureCounts.Count(from, one, many) + " a " + SelectiveStructureCounts.Count(to, one, many));
            }
        }
    }
}
