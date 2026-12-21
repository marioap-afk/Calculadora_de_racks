using System;
using System.Linq;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>The square metres of floor of a mezzanine, the only place that measures them: what its plans draw as floor, by floor and by place. Lines, aisles, cells and floors are counted from 0.</summary>
    public static class MezzanineAreas
    {
        private const double SquareInchInMeters = 0.00064516;

        /// <summary>The floor inside a front of a rack or, in a line of posts, the strip over its larguero where the floors of its two aisles meet.</summary>
        public static double OfFront(MezzanineAssembly assembly, int line, int cell, int floor) =>
            MezzanineRules.HasInside(MezzanineRules.TypeAt(assembly.Rack, line, cell), floor) || MezzanineRules.HasFloorAcross(assembly.Rack, line, cell, floor) ? Meters(assembly, cell, assembly.DepthOf(line)) : 0.0;

        /// <summary>The floor of an aisle in a cell, or the one that goes on over the separators of two fondos. What an edge gives to is of another structure.</summary>
        public static double OfAisle(MezzanineAssembly assembly, int aisle, int cell, int floor) => !MezzanineRules.IsEdge(assembly.Rack, aisle)
            && (MezzanineRules.HasFloor(assembly.Rack, aisle, cell, floor) || MezzanineRules.HasFloorOver(assembly.Rack, aisle, cell, floor)) ? Meters(assembly, cell, assembly.Rack.Aisles[aisle].Width) : 0.0;

        /// <summary>The whole floor: what is over the racks, with what there is between their fondos, and what is over the aisles, with the lines of posts among them.</summary>
        public static (double Racks, double Aisles) Of(MezzanineAssembly assembly, int floor)
        {
            var (racks, aisles) = (0.0, 0.0);
            var lines = assembly.Rack.Lines;
            for (var cell = 0; cell < assembly.Rack.CellCount; cell++)
                for (var line = 0; line < lines.Count; line++)
                {
                    if (lines[line].Kind == MezzanineLineKind.Rack) racks += OfFront(assembly, line, cell, floor);
                    else aisles += OfFront(assembly, line, cell, floor);
                    if (assembly.Rack.Aisles[line].Use == MezzanineAisleUse.Separator) racks += OfAisle(assembly, line, cell, floor);
                    else aisles += OfAisle(assembly, line, cell, floor);
                }

            return (racks, aisles);
        }

        /// <summary>The floor of the whole mezzanine.</summary>
        public static double Total(MezzanineAssembly assembly) => Enumerable.Range(0, assembly.Rack.FloorCount).Select(floor => Of(assembly, floor)).Sum(area => area.Racks + area.Aisles);

        /// <summary>«753.4 m²».</summary>
        public static string Text(double meters) => Number(meters) + " m²";

        public static string Number(double meters) => MezzanineNumbers.Grouped(Math.Round(meters, 1, MidpointRounding.AwayFromZero));

        private static double Meters(MezzanineAssembly assembly, int cell, double depth) => (assembly.PostXs[cell + 1] - assembly.PostXs[cell]) * depth * SquareInchInMeters;
    }
}
