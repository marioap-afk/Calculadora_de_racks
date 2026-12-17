using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-74 Lote 21 (ADR-0066): the templates of the drawing that follow the variables a write changes. They go after the variables, in the same
    /// transaction: the drawing is read again as the variables left it, the rules say what each template and each rack becomes
    /// (<see cref="DrawingTemplatesRules.PlanFollow"/>), and each rack is checked and written as the one of a save of the page «Plantillas». What
    /// fails discards everything, the variables too.
    /// </summary>
    internal sealed partial class RackCadUpdateAllUnits
    {
        /// <summary>What the templates wrote after the variables, or why nothing can be written.</summary>
        private sealed record TemplatesApplied(string Error, TemplatesFollowPlan Plan, int Views, string Warning);

        private TemplatesApplied FollowTemplates(VariablesDoorWrite write, ProjectVariablesReadResult before)
        {
            var now = DrawingTemplatesData.ReadDrawing(_document);
            var plan = DrawingTemplatesRules.PlanFollow(now.Register, now.Racks, before, now.Variables, _variablesProducts, _requestId, write.Session);
            if (!plan.CanWrite) return new TemplatesApplied(plan.Reason, plan, 0, null);

            // The register first: the write of a rack adds to it the templates that only the rack has (DrawingTemplatesData.Adopt).
            if (plan.ChangesTemplates) DrawingTemplatesData.Write(_document, plan.RegisterJson);
            var (views, warnings) = (0, new List<string>());
            if (plan.Notice != null) warnings.Add(plan.Notice);
            foreach (var item in plan.Racks)
            {
                var check = Preflight(item);
                var applied = check.CanWrite ? ApplyOne(item, check) : UpdateAllApplied.Failed(check.Reason);
                if (!applied.Written) return new TemplatesApplied("El rack " + UpdateAllText.Quoted(item.Name) + " usa una plantilla con esas variables. " + applied.Reason, plan, views, null);
                if (!string.IsNullOrWhiteSpace(applied.Warning)) warnings.Add(UpdateAllText.Quoted(item.Name) + ": " + applied.Warning.Trim());
                views += RackCommandSupport.FindRackBlocks(_document, item.RackId).Count;
            }

            return new TemplatesApplied(null, plan, views, warnings.Count == 0 ? null : string.Join(" ", warnings));
        }

        private static string Joined(string first, string second)
            => string.Join(" ", new[] { first, second }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part.Trim())) is { Length: > 0 } text ? text : null;
    }
}
