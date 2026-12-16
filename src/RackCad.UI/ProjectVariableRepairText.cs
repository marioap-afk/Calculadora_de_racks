using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.ProjectVariables;

namespace RackCad.UI
{
    /// <summary>
    /// What the window TELLS the user before a repair (I-48 G4B.1).
    ///
    /// <para>
    /// It is a separate, pure function of the projection because the disclosure has to be verifiable on its
    /// own. The operation is rack-scoped: repairing from a selected row removes EVERY repairable broken
    /// binding of that rack. Wording that spoke of "esta propiedad" collected a consent narrower than the
    /// action — the user confirmed one row and two disappeared.
    /// </para>
    /// <para>
    /// It DERIVES nothing. The complete set, whether the rack can be repaired and why it cannot all arrive
    /// decided in <see cref="BrokenBindingRow"/>; this composes a sentence out of them. In particular it never
    /// rebuilds the set by grouping the other rows: that would be a second answer to "what does this repair
    /// touch", and the two answers would eventually disagree.
    /// </para>
    /// </summary>
    public static class ProjectVariableRepairText
    {
        public static string DescribeFailure(VariableMutationPreflightResult result)
        {
            if (result == null || result.IsSuccess)
            {
                return string.Empty;
            }

            if (result.AttemptedStateFailure != null)
            {
                return DescribeAttemptedFailure(
                    result.AttemptedStateFailure,
                    result.PriorBlockingReasons,
                    result.AttemptedStateFailure.RackId);
            }

            return result.Error ?? string.Join(", ", result.PresentationFailure?.DiagnosticCodes ?? new string[0]);
        }

        internal static string DescribeRecovery(
            RecoveryAssessment assessment,
            string rackId,
            bool repairWillAbort = false)
        {
            if (assessment == null)
            {
                return string.Empty;
            }

            if (assessment.RackRepairability == RackRepairability.Blocked)
            {
                return "El rack está bloqueado; primero debe resolverse su autoridad antes de ofrecer una reparación.";
            }

            var parts = new List<string>();
            if (assessment.IsCandidate)
            {
                parts.Add("Corregir " + assessment.Candidate + " permitiría recuperar esta fuente.");
            }

            foreach (var reason in assessment.BlockingReasons)
            {
                switch (reason)
                {
                    case RecoveryBlockingReason.OtherInvalidSources:
                        var racks = assessment.BlockingReasonData
                            .Where(item => item.StartsWith("rack=", System.StringComparison.Ordinal))
                            .Select(item => item.Substring(5).Split(';')[0])
                            .Distinct(System.StringComparer.OrdinalIgnoreCase)
                            .ToArray();
                        if (racks.Any(item => string.Equals(item, rackId, System.StringComparison.OrdinalIgnoreCase)))
                        {
                            parts.Add("Hay otras fuentes inválidas en este rack.");
                        }
                        else if (racks.Length > 0)
                        {
                            parts.Add("Hay otras fuentes inválidas en los racks " + string.Join(", ", racks) + ".");
                        }

                        break;
                    case RecoveryBlockingReason.SeveralRecoveryUnits:
                        parts.Add("No puede garantizarse la recuperación con un solo cambio; intervienen " +
                                  string.Join(", ", assessment.RecoveryUnits) + ".");
                        break;
                    case RecoveryBlockingReason.NonSimpleCycle:
                        parts.Add("El ciclo no es simple: " + string.Join(", ", assessment.SourceRoots) +
                                  ". No puede garantizarse la recuperación con un solo cambio.");
                        break;
                    case RecoveryBlockingReason.DiscoveryIndeterminate:
                        var aborts = assessment.BlockingReasonData
                            .Where(item => !item.StartsWith("remove:", System.StringComparison.Ordinal))
                            .ToArray();
                        parts.Add("No se pudo completar el descubrimiento" +
                                  (aborts.Length == 0 ? "." : ": " + string.Join(", ", aborts) + "."));
                        break;
                }
            }

            if (assessment.RackRepairability == RackRepairability.Repairable && !repairWillAbort)
            {
                var removals = assessment.BlockingReasonData
                    .Where(item => item.StartsWith("remove:", System.StringComparison.Ordinal))
                    .Select(item => item.Substring("remove:".Length))
                    .ToArray();
                if (removals.Length > 0)
                {
                    parts.Add("Reparar el rack eliminará estas fórmulas: " + string.Join("; ", removals) + ".");
                }
            }

            return string.Join(" ", parts);
        }

        internal static string DescribeAttemptedFailure(
            AttemptedStateFailure attempted,
            IReadOnlyList<string> priorBlockingReasons,
            string rackId)
        {
            if (attempted == null)
            {
                return string.Empty;
            }

            var text = new StringBuilder();
            text.Append(attempted.Category);
            if (attempted.DiagnosticCodes.Count > 0)
            {
                text.Append(": ").Append(string.Join(", ", attempted.DiagnosticCodes));
            }

            text.Append(" en el estado intentado del rack ").Append(attempted.RackId ?? rackId).Append('.');
            if (priorBlockingReasons != null && priorBlockingReasons.Count > 0)
            {
                text.Append(" Contexto antes de la corrección: ")
                    .Append(string.Join("; ", priorBlockingReasons)).Append('.');
            }

            return text.ToString();
        }

        /// <summary>
        /// The disclosure for the selected row. Names the RACK, the size of the complete set, and every
        /// binding that will be removed with the literal that governs afterwards.
        /// </summary>
        internal static string Describe(BrokenBindingRow broken)
        {
            if (broken == null)
            {
                return string.Empty;
            }

            if (!broken.RackCanRepair)
            {
                // A diagnostic, not an offer: promising the stored literal here would promise a change that
                // cannot be applied at all while the rack carries a fatal state.
                return "Este rack no se puede reparar. " + (broken.RackBlockingReason ?? "Estado no interpretable.")
                       + " La fila se muestra solo como diagnóstico.";
            }

            var batch = broken.RepairBatch;

            return "Reparar actúa sobre el RACK " + batch.RackId + " completo: se retirarán TODOS los vínculos "
                   + "rotos reparables que tiene (" + batch.Count.ToString(CultureInfo.InvariantCulture) + "), "
                   + "no solo la fila seleccionada. " + Enumerate(batch)
                   + " No hay valor efectivo que materializar: tras reparar gobernarán los valores indicados, así que la "
                   + "geometría puede cambiar.";
        }

        /// <summary>
        /// The racks that cannot be repaired at all because their views do not agree on a single authored
        /// state. Shown as a diagnostic: they contribute no repair row, and none of them is actionable.
        /// </summary>
        internal static string DescribeUnresolvable(IReadOnlyList<RackWithoutAuthority> racks)
        {
            if (racks == null || racks.Count == 0)
            {
                return string.Empty;
            }

            var text = new System.Text.StringBuilder();

            text.Append(racks.Count == 1
                ? "Un rack no se puede reparar todavía porque sus vistas no coinciden: "
                : racks.Count.ToString(CultureInfo.InvariantCulture) +
                  " racks no se pueden reparar todavía porque sus vistas no coinciden: ");

            for (var i = 0; i < racks.Count; i++)
            {
                if (i > 0)
                {
                    text.Append(" · ");
                }

                text.Append(racks[i].Reason);
            }

            return text.ToString();
        }

        /// <summary>Every binding of the batch, with the three data a decision needs.</summary>
        private static string Enumerate(RackRepairBatch batch)
        {
            var text = new System.Text.StringBuilder();

            for (var i = 0; i < batch.Bindings.Count; i++)
            {
                var binding = batch.Bindings[i];

                text.Append(i == 0 ? "Se quitarán: " : "; ");
                text.Append('\'');
                text.Append(binding.PropertyId);
                text.Append("' -> '");
                text.Append(binding.VariableId);
                text.Append("' (valor tras reparar ");
                // I-74 Lote 07 (re-revisión, C): a yes/no or an option in words, never the number of the session.
                text.Append(binding.BecomesAutomatic ? "automático"
                    : PropertyId.TryParse(binding.PropertyId?.ToString(), out var property)
                      && SelectiveLinkedPropertyLabels.ValueText(property, binding.StoredLiteral) is { } words && !words.EndsWith(" in", System.StringComparison.Ordinal)
                        ? words
                        : binding.StoredLiteral.ToString("0.###", CultureInfo.InvariantCulture));
                text.Append(')');
            }

            text.Append('.');
            return text.ToString();
        }
    }
}
