using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What the links of a rack gave: whether there is a design with their numbers, why not, and which ones are others now.</summary>
    public abstract class EffectiveDesignResult
    {
        private protected EffectiveDesignResult(string error, IReadOnlyDictionary<PropertyId, string> variables, IReadOnlyList<PropertyId> moved, string report,
            string failedProperty, string failedVariable)
        {
            Error = error;
            Variables = variables ?? new Dictionary<PropertyId, string>();
            Moved = moved ?? Array.Empty<PropertyId>();
            Report = string.IsNullOrWhiteSpace(report) ? null : report;
            FailedProperty = failedProperty;
            FailedVariable = failedVariable;
        }

        public abstract bool IsSuccess { get; }

        /// <summary>Why there is no design: which property, and what is wrong with its link.</summary>
        public string Error { get; }

        /// <summary>True when a link gives another number than the one the rack had.</summary>
        public bool Changed => Moved.Count > 0;

        /// <summary>The properties whose link gives another number than the one the rack had, in the order of the fields.</summary>
        public IReadOnlyList<PropertyId> Moved { get; }

        /// <summary>What the variable of each property linked directly to one is called, for the fields of the window.</summary>
        public IReadOnlyDictionary<PropertyId, string> Variables { get; }

        /// <summary>What rebuilding the rack left to say, as its editor says it; null when there is nothing.</summary>
        public string Report { get; }

        /// <summary>The property of the link that gives no value, as it is stored; null when the failure is not of one link.</summary>
        public string FailedProperty { get; }

        /// <summary>The variable that link names, as it is stored; null for none.</summary>
        public string FailedVariable { get; }
    }

    /// <summary>The same with the design to draw, to count and to edit; null when a link gives no value.</summary>
    public sealed class EffectiveDesignResult<TDesign> : EffectiveDesignResult
        where TDesign : class
    {
        private EffectiveDesignResult(TDesign design, string error, IReadOnlyDictionary<PropertyId, string> variables, IReadOnlyList<PropertyId> moved, string report,
            string failedProperty, string failedVariable)
            : base(error, variables, moved, report, failedProperty, failedVariable) => Design = design;

        public TDesign Design { get; }

        public override bool IsSuccess => Design != null;

        internal static EffectiveDesignResult<TDesign> Of(
            TDesign design, IReadOnlyDictionary<PropertyId, string> variables = null, IReadOnlyList<PropertyId> moved = null, string report = null)
            => new EffectiveDesignResult<TDesign>(design, null, variables, moved, report, null, null);

        internal static EffectiveDesignResult<TDesign> Failed(string error, BindingInspection link = null)
            => new EffectiveDesignResult<TDesign>(null, error, null, null, null, link?.PropertyId.Value, link?.RawVariableId);

        /// <summary>The same result over what <paramref name="select"/> takes of the design.</summary>
        internal EffectiveDesignResult<TOther> As<TOther>(Func<TDesign, TOther> select)
            where TOther : class
            => EffectiveDesignResult<TOther>.Same(Design == null ? null : select(Design), this);

        private static EffectiveDesignResult<TDesign> Same(TDesign design, EffectiveDesignResult other)
            => new EffectiveDesignResult<TDesign>(design, other.Error, other.Variables, other.Moved, other.Report, other.FailedProperty, other.FailedVariable);
    }

    /// <summary>
    /// The resolver of the variables of a rack whose links travel in its design (I-74 Lotes 15 and 17, ADR-0064 §2): every place that draws,
    /// counts, measures or edits one asks it first. A rack with no links is returned as it is, and its variables are not even looked at. A link
    /// that gives no value is never replaced by the number the rack had: the rack is refused with the reason. When a value is another one, it is
    /// put as if it were typed in its field, with the draft of the window: the counts first, because they add and take the elements of the
    /// measures.
    /// </summary>
    internal static class EffectiveDesigns
    {
        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        internal static EffectiveDesignResult<LinkedRackDesign> Resolve(LinkedRackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (design == null) return Failed("No se pudieron leer los datos del rack.");
            if (!design.HasLinks) return EffectiveDesignResult<LinkedRackDesign>.Of(design);
            if (registry == null) return Failed("El rack tiene campos gobernados por variables, y las variables de este dibujo no se consultaron.");
            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            return accreditation.IsUsable ? ResolveAgainst(design, accreditation.Registry, catalog) : Failed(accreditation.Error ?? registry.Error);
        }

        internal static EffectiveDesignResult<LinkedRackDesign> ResolveAgainst(LinkedRackDesign design, UsableProjectVariablesRegistry registry, RackCatalog catalog)
        {
            if (!design.HasLinks) return EffectiveDesignResult<LinkedRackDesign>.Of(design);

            var assessment = design.Assess(registry, catalog);
            if (assessment.Outcome != RackRepairability.Healthy)
            {
                var broken = assessment.Inspections.FirstOrDefault(link => !link.IsHealthy);
                return Failed(DesignLinks.Say(broken) ?? assessment.BlockingReason, broken);
            }

            var names = new Dictionary<PropertyId, string>();
            var values = new List<(DraftLinkedProperty Row, double Value)>();
            foreach (var inspection in assessment.Inspections)
            {
                design.TryGet(inspection.PropertyId, out var row);
                values.Add((row, inspection.EffectiveValue.Value));
                if (inspection.Target is { } target) names[row.PropertyId] = target.Name;
            }

            foreach (var (row, value) in values)
            {
                if (row.Refuses(value, catalog) is { } refused) return Failed(row.Text.Title + ": " + refused);
            }

            var moved = values.Where(value => !value.Row.Same(design.NumberOf(value.Row, catalog), value.Value)).OrderBy(value => value.Row.Text.Order)
                .Select(value => value.Row.PropertyId).ToList();
            return moved.Count == 0 ? EffectiveDesignResult<LinkedRackDesign>.Of(design, names) : Put(design, values, names, moved, catalog);
        }

        private static EffectiveDesignResult<LinkedRackDesign> Put(
            LinkedRackDesign design, IReadOnlyList<(DraftLinkedProperty Row, double Value)> values, IReadOnlyDictionary<PropertyId, string> names,
            IReadOnlyList<PropertyId> moved, RackCatalog catalog)
        {
            if (catalog == null && design.NeedsProducts) return Failed("Sin el catálogo no se pueden poner en el rack los valores de sus variables.");
            var draft = design.Edit(catalog, names, out var refused);
            if (draft == null) return Failed(refused);
            foreach (var (row, value) in values.OrderBy(value => value.Row.PutOrder).ThenBy(value => value.Row.Text.Order))
            {
                if (draft.ValueOf(row.PropertyId) is null) continue; // a count took the element away, and its link goes with it
                draft.SetSource(new[] { row.PropertyId }, draft.StateOf(row.PropertyId), value, names.TryGetValue(row.PropertyId, out var name) ? name : null);
            }

            if (!draft.ComposeLinks(out var error)) return Failed(error);
            // What its editor does not let be written by hand, a variable does not write either.
            if (draft.ComposedBlock is { } blocked) return Failed(blocked);
            var composed = draft.ComposedDesign;
            return LostIn(composed, values, catalog) is { } lost ? Failed(lost) : EffectiveDesignResult<LinkedRackDesign>.Of(composed, names, moved, draft.ComposedReport);
        }

        // The design is read again as whoever opens it reads it: a rack that does not give back what its variables say would be another one every
        // time it is read, and it could never be written again (revisión independiente del Lote 17). It is refused before it is drawn.
        private static string LostIn(LinkedRackDesign composed, IReadOnlyList<(DraftLinkedProperty Row, double Value)> values, RackCatalog catalog)
        {
            if (composed.ReadError(catalog) is { } unread) return unread;
            foreach (var (row, value) in values)
            {
                if (composed.Links.ContainsKey(row.PropertyId.Value) && composed.Exists(row, catalog) && !row.Same(composed.NumberOf(row, catalog), value))
                    return row.Text.Title + ": el rack no guarda el valor que le da su variable. No se cambió nada.";
            }

            return null;
        }

        private static EffectiveDesignResult<LinkedRackDesign> Failed(string error, BindingInspection link = null) => EffectiveDesignResult<LinkedRackDesign>.Failed(error, link);
    }
}
