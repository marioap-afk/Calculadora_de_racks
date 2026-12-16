using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>The design of a Dinámico with the numbers its links give, or why it has none.</summary>
    public sealed class DynamicEffectiveDesignResult
    {
        private DynamicEffectiveDesignResult(
            DynamicRackDesign design, string error, bool changed, IReadOnlyDictionary<PropertyId, string> variables)
        {
            Design = design;
            Error = error;
            Changed = changed;
            Variables = variables ?? new Dictionary<PropertyId, string>();
        }

        /// <summary>The design to draw, to count and to edit; null when a link gives no value.</summary>
        public DynamicRackDesign Design { get; }

        /// <summary>Why there is no design: which property, and what is wrong with its link.</summary>
        public string Error { get; }

        /// <summary>True when a link gives another number than the one the rack had.</summary>
        public bool Changed { get; }

        /// <summary>What the variable of each property linked directly to one is called, for the fields of the window.</summary>
        public IReadOnlyDictionary<PropertyId, string> Variables { get; }

        public bool IsSuccess => Design != null;

        /// <summary>The properties whose link gives another number than the one the rack had, in the order of the fields.</summary>
        public IReadOnlyList<PropertyId> Moved { get; private init; } = Array.Empty<PropertyId>();

        /// <summary>What rebuilding the rack left to say, as its editor says it; null when there is nothing.</summary>
        public string Report { get; private init; }

        /// <summary>The property of the link that gives no value, as it is stored; null when the failure is not of one link.</summary>
        public string FailedProperty { get; private init; }

        /// <summary>The variable that link names, as it is stored; null for none.</summary>
        public string FailedVariable { get; private init; }

        internal static DynamicEffectiveDesignResult Of(
            DynamicRackDesign design, IReadOnlyDictionary<PropertyId, string> variables = null, IReadOnlyList<PropertyId> moved = null, string report = null)
            => new DynamicEffectiveDesignResult(design, null, moved is { Count: > 0 }, variables)
            {
                Moved = moved ?? Array.Empty<PropertyId>(),
                Report = string.IsNullOrWhiteSpace(report) ? null : report,
            };

        internal static DynamicEffectiveDesignResult Failed(string error, BindingInspection link = null)
            => new DynamicEffectiveDesignResult(null, error, false, null) { FailedProperty = link?.PropertyId.Value, FailedVariable = link?.RawVariableId };
    }

    /// <summary>
    /// The resolver of the variables of a Dinámico (I-74 Lote 15, ADR-0064 §2): every place that draws, counts, measures or edits one asks it
    /// first. A rack with no links is returned as it is, and its variables are not even looked at. A link that gives no value is never replaced by
    /// the number the rack had: the rack is refused with the reason. When a value is another one, it is put as if it were typed in its field, with
    /// the draft of the window (<see cref="DynamicDraftEditor"/>): the counts first, because they add and take the elements of the measures.
    /// </summary>
    public static class DynamicEffectiveDesign
    {
        /// <summary>
        /// What RACKEDITAR says instead of opening the classic editor on a Dinámico with fields governed by variables: that editor is Legacy
        /// (ADR-0052), knows no link and would drop them all when it saves. Null for any other, and for a design that cannot be read.
        /// </summary>
        public static string ClassicEditNotice(string designJson)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(designJson) && DynamicLinks.Any(new RackProjectStore().Deserialize(designJson)?.DynamicDesign)
                    ? "Este rack tiene campos gobernados por variables: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico."
                    : null;
            }
            catch (InvalidOperationException)
            {
                return null; // the classic path reports its own failure, as it always did
            }
        }

        /// <summary>The same with the register as a document, for who already read it: null is a drawing with no variables.</summary>
        public static DynamicEffectiveDesignResult ResolveDocument(DynamicRackDesign design, ProjectVariablesDocument registry, RackCatalog catalog)
            => Resolve(design, registry == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(registry), catalog);

        /// <summary>The design with what the variables of the drawing give (<paramref name="registry"/> as it was read there).</summary>
        public static DynamicEffectiveDesignResult Resolve(DynamicRackDesign design, ProjectVariablesReadResult registry, RackCatalog catalog)
        {
            if (design == null) return DynamicEffectiveDesignResult.Failed("No se pudieron leer los datos del rack.");
            if (!DynamicLinks.Any(design)) return DynamicEffectiveDesignResult.Of(design);
            if (registry == null)
            {
                return DynamicEffectiveDesignResult.Failed(
                    "El rack tiene campos gobernados por variables, y las variables de este dibujo no se consultaron.");
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            return accreditation.IsUsable
                ? ResolveAgainst(design, accreditation.Registry, catalog)
                : DynamicEffectiveDesignResult.Failed(accreditation.Error ?? registry.Error);
        }

        internal static DynamicEffectiveDesignResult ResolveAgainst(DynamicRackDesign design, UsableProjectVariablesRegistry registry, RackCatalog catalog)
        {
            if (!DynamicLinks.Any(design)) return DynamicEffectiveDesignResult.Of(design);

            var assessment = DynamicLinks.Assess(design, registry, catalog);
            if (assessment.Outcome != RackRepairability.Healthy)
            {
                var broken = assessment.Inspections.FirstOrDefault(link => !link.IsHealthy);
                return DynamicEffectiveDesignResult.Failed(DynamicLinks.Say(broken) ?? assessment.BlockingReason, broken);
            }

            var names = new Dictionary<PropertyId, string>();
            var values = new List<(DynamicLinkedProperty Row, double Value)>();
            foreach (var inspection in assessment.Inspections)
            {
                DynamicLinkedProperties.TryGet(inspection.PropertyId, out var row);
                values.Add((row, inspection.EffectiveValue.Value));
                if (inspection.Target is { } target) names[row.PropertyId] = target.Name;
            }

            foreach (var (row, value) in values)
            {
                if (row.Refuses(value, catalog) is { } refused) return DynamicEffectiveDesignResult.Failed(row.Text.Title + ": " + refused);
            }

            var moved = values.Where(value => !Same(value.Row, value.Row.Read(design, catalog), value.Value)).OrderBy(value => value.Row.Text.Order)
                .Select(value => value.Row.PropertyId).ToList();
            return moved.Count == 0 ? DynamicEffectiveDesignResult.Of(design, names) : Put(design, values, names, moved, catalog);
        }

        private static DynamicEffectiveDesignResult Put(
            DynamicRackDesign design, IReadOnlyList<(DynamicLinkedProperty Row, double Value)> values, IReadOnlyDictionary<PropertyId, string> names,
            IReadOnlyList<PropertyId> moved, RackCatalog catalog)
        {
            if (catalog == null) return DynamicEffectiveDesignResult.Failed("Sin el catálogo no se pueden poner en el rack los valores de sus variables.");
            var draft = new DynamicDraftEditor(catalog);
            draft.LoadFrom(design, null, names);
            // A post the catalog does not have would give way to the default one: a change of a variable does not change the post of a rack, unless
            // it is the variable of its post.
            if (draft.MissingPost is { } post && !values.Any(value => value.Row.PropertyId == DynamicLinkedProperties.Post))
            {
                return DynamicEffectiveDesignResult.Failed(
                    "El poste «" + post + "» del rack no está en el catálogo, y una variable no cambia el poste de un rack. Elige antes un poste del catálogo en su editor.");
            }

            // The fronts first, then the counts of each front that stays, and then the measures of what there is.
            foreach (var (row, value) in values.OrderBy(value => value.Row.IsCount ? value.Row.Place.HasValue ? 1 : 0 : 2).ThenBy(value => value.Row.Text.Order))
            {
                if (draft.ValueOf(row.PropertyId) is null) continue; // a count took the element away, and its link goes with it
                draft.SetSource(new[] { row.PropertyId }, draft.StateOf(row.PropertyId), value, names.TryGetValue(row.PropertyId, out var name) ? name : null);
            }

            return draft.Recompose()
                ? DynamicEffectiveDesignResult.Of(draft.Design, names, moved, draft.LastRebuildReport)
                : DynamicEffectiveDesignResult.Failed(draft.LastError);
        }

        // A whole number is written rounded, so it is compared as the whole number it is; and a depth that the rack would not tell from the one it has
        // (48 in from a formula in millimeters is 48.00000000000001) is the same: it is never written, so it would look changed for ever.
        private static bool Same(DynamicLinkedProperty row, double now, double value)
            => LinkedPropertyDomains.IsWholeNumber(row.Domain) ? now == Math.Round(value)
                : row.PropertyId == DynamicLinkedProperties.PalletDepth ? Math.Abs(now - value) < DynamicEditorDesignAssembler.SameDepth
                : now == value;
    }
}
