using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>A Dinámico with links, with ONE design proven for every view of it, and those views (I-74 Lote 15, ADR-0064).</summary>
    public sealed class DynamicVariableRack
    {
        internal DynamicVariableRack(string rackId, DynamicRackDesign design, IReadOnlyList<ProjectVariableScanEntry> siblings)
        {
            RackId = rackId;
            Design = design;
            Siblings = siblings;
        }

        public string RackId { get; }

        /// <summary>The name the rack has in the drawing.</summary>
        public string Name => Siblings[0].Envelope?.Name;

        public DynamicRackDesign Design { get; }

        /// <summary>Every view of the rack: what a change of its variables redraws.</summary>
        public IReadOnlyList<ProjectVariableScanEntry> Siblings { get; }
    }

    /// <summary>
    /// The Dinámicos a change of variables touches (I-74 Lote 15): the same rules as the racks of the Selectivo in
    /// <see cref="ProjectVariableConsumerDiscovery"/>. A rack with no links at all does not take part, and nothing is demanded of it.
    /// </summary>
    internal static class DynamicVariableRacks
    {
        /// <summary>The racks with a link, or with a view that has one this version cannot read, in the order of the sweep.</summary>
        internal static IReadOnlyList<(string RackId, IReadOnlyList<ProjectVariableScanEntry> Views)> Linked(IReadOnlyList<ProjectVariableScanEntry> entries)
            => (entries ?? Array.Empty<ProjectVariableScanEntry>())
                .Where(entry => entry is { IsDynamic: true } && !string.IsNullOrWhiteSpace(entry.RackId))
                .GroupBy(entry => entry.RackId, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Any(entry => entry.LinkedDynamic != null || entry.UnreadableLinks))
                .Select(group => (group.Key, (IReadOnlyList<ProjectVariableScanEntry>)group.ToList())).ToList();

        /// <summary>The racks that read one of <paramref name="targets"/>; why it cannot be known, or null, in <paramref name="error"/>.</summary>
        internal static IReadOnlyList<DynamicVariableRack> Reading(
            IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyCollection<VariableId> targets, out string error)
        {
            error = null;
            var racks = new List<DynamicVariableRack>();
            foreach (var (rackId, views) in Linked(entries))
            {
                if (views.Any(view => view.UnreadableLinks || !Understood(view.LinkedDynamic)))
                {
                    error = "El rack " + rackId + " tiene una vista que esta versión no puede interpretar, "
                            + "así que no se puede afirmar si usa la variable. La operación se cancela sin tocar nada.";
                    return Array.Empty<DynamicVariableRack>();
                }

                var readers = views.Count(view => DynamicLinks.VariablesOf(view.LinkedDynamic).Any(targets.Contains));
                if (readers == 0) continue;
                if (readers != views.Count)
                {
                    error = "Las vistas del rack " + rackId + " discrepan sobre el vínculo con esta variable: "
                            + "unas la usan y otras no. No hay respuesta correcta que no sea cancelar.";
                    return Array.Empty<DynamicVariableRack>();
                }

                if (One(rackId, views, out error) is not { } rack) return Array.Empty<DynamicVariableRack>();
                racks.Add(rack);
            }

            return racks;
        }

        /// <summary>The rack as one design, when every view has it; otherwise null and why, in <paramref name="error"/>.</summary>
        internal static DynamicVariableRack One(string rackId, IReadOnlyList<ProjectVariableScanEntry> views, out string error)
        {
            error = null;
            if (views.Any(view => view.LinkedDynamic == null))
            {
                error = views.Any(view => view.UnreadableLinks)
                    ? "El rack " + rackId + " tiene una vista cuyo diseño no se puede interpretar. No se elige otra hermana."
                    : Divergent(rackId);
                return null;
            }

            if (RackSiblingDesigns.Compare(rackId, views.Select(view => new RackSiblingView(view.DefinitionId, view.Envelope)).ToList()).Coincide)
                return new DynamicVariableRack(rackId, views[0].LinkedDynamic, views);
            error = Divergent(rackId);
            return null;
        }

        /// <summary>The rack of that identity, when it is a Dinámico with links and one design; null otherwise.</summary>
        internal static DynamicVariableRack Find(IReadOnlyList<ProjectVariableScanEntry> entries, string rackId)
        {
            var found = Linked(entries).FirstOrDefault(rack => string.Equals(rack.RackId, rackId, StringComparison.OrdinalIgnoreCase));
            return found.Views == null ? null : One(found.RackId, found.Views, out _);
        }

        /// <summary>The symbols the links of a design read.</summary>
        internal static IEnumerable<SymbolId> SymbolsOf(DynamicRackDesign design)
            => DynamicLinks.VariablesOf(design).Select(variable => SymbolId.ProjectVariable(variable.Value));

        /// <summary>Which fields of each rack use the variable, by their name and inside a formula, as the pages say it.</summary>
        internal static IReadOnlyList<VariableConsumerSummary> Summarize(IReadOnlyList<DynamicVariableRack> racks, VariableId variable)
            => racks.Select(rack =>
            {
                var reading = DynamicLinks.PropertiesReading(rack.Design, variable);
                var direct = DynamicLinks.PropertiesBoundTo(rack.Design, variable);
                return new VariableConsumerSummary(rack.RackId, rack.Name, direct.Select(property => property.Value).ToList(),
                    reading.Except(direct).Select(property => property.Value).ToList());
            }).ToList();

        private static bool Understood(DynamicRackDesign design)
            => design == null || design.ValueLinks.All(link => DynamicLinks.TryRead(link.Key, link.Value, out _, out _));

        private static string Divergent(string rackId)
            => "Las vistas del rack " + rackId + " tienen diseños divergentes. "
               + "No se cotiza ni se propaga desde una hermana elegida a dedo: reconcilia el rack primero.";
    }

    /// <summary>
    /// A Dinámico of a plan: the design its views will hold and the views (I-74 Lote 15). Its stored numbers are the ones its links give, so there
    /// is one design, the one written and the one drawn. <see cref="Before"/> is the design the plan was made from, checked again at the commit.
    /// </summary>
    public sealed class DynamicRackMutation
    {
        public DynamicRackMutation(
            string rackId, string name, DynamicRackDesign before, DynamicRackDesign output, IReadOnlyList<ProjectVariableScanEntry> destinations,
            string report = null)
        {
            RackId = rackId;
            Name = name;
            Before = before;
            Output = output;
            Destinations = destinations;
            Report = report;
        }

        public string RackId { get; }

        public string Name { get; }

        public DynamicRackDesign Before { get; }

        public DynamicRackDesign Output { get; }

        public IReadOnlyList<ProjectVariableScanEntry> Destinations { get; }

        /// <summary>What rebuilding the rack left to say (cabeceras that lost what they had by hand), as its editor says it; or null.</summary>
        public string Report { get; }
    }
}
