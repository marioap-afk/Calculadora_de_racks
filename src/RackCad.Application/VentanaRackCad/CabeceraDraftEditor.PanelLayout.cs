using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    public sealed class CabeceraPanelLayout
    {
        internal CabeceraPanelLayout(string baseline, RackFrameConfiguration frame, bool setsGeneralClear, IReadOnlyList<string> changes)
        {
            Baseline = baseline;
            Frame = frame;
            SetsGeneralClear = setsGeneralClear;
            Changes = changes;
        }

        internal string Baseline { get; }
        internal RackFrameConfiguration Frame { get; }
        internal bool SetsGeneralClear { get; }
        public IReadOnlyList<string> Changes { get; }
    }

    public sealed partial class CabeceraDraftEditor
    {
        /// <summary>Plans a standalone edit at the current post height, keeping the original draft available for Cancel.</summary>
        public CabeceraEdit PreviewPanelLayout(double clear, int? panelIndex, out CabeceraPanelLayout preview)
        {
            preview = null;
            if (Context.Embedded) return CabeceraEdit.Refuse("El recálculo de claros se aplica a una cabecera suelta.");
            var minimum = MinimumPanelClear;
            if (!(minimum > 0.0)) return CabeceraEdit.Refuse("No se conoce el alto de la placa de celosía.");
            if (!double.IsFinite(clear) || clear < minimum) return CabeceraEdit.Refuse(ClearText);
            if (panelIndex.HasValue && (panelIndex.Value < 0 || panelIndex.Value >= PanelCount))
                return CabeceraEdit.Refuse("Elige un solo panel.");

            var old = Ordered(_config);
            if (old.Count == 0) return CabeceraEdit.Refuse("Agrega la primera horizontal antes de recalcular los paneles.");
            var prefixCount = panelIndex.GetValueOrDefault(-1) + 1;
            var first = prefixCount == 0 ? old[0].Elevation : Round(old[prefixCount - 1].Elevation + clear);
            var spacing = panelIndex.HasValue ? _config.PanelClear : clear;
            if (!double.IsFinite(spacing) || spacing < minimum)
                return CabeceraEdit.Refuse("Ajusta primero el claro general. " + ClearText);

            if (!TryPanelElevations(first, spacing, minimum, out var suffix, out var regularCount, out var reason))
                return CabeceraEdit.Refuse(reason);
            if (!panelIndex.HasValue && regularCount < 2)
                return CabeceraEdit.Refuse("Con ese claro general no cabe ningún panel regular a la altura actual.");

            var positions = old.Take(prefixCount).Select(h => h.Elevation).Concat(suffix).ToList();
            var next = Snapshot();
            next.PanelClear = spacing;
            RebuildPanelLayout(next, positions, prefixCount, prefixCount + regularCount - 1);
            if (IsStructural)
            {
                var resolution = LooseCabecera.Resolve(next, _catalog);
                if (!resolution.IsResolved) return CabeceraEdit.Refuse(LooseCabecera.Reason(resolution.Reasons));
            }

            var changes = PanelLayoutChanges(old, next);
            preview = new CabeceraPanelLayout(Json, next, !panelIndex.HasValue, changes);
            return CabeceraEdit.Done();
        }

        public CabeceraEdit ApplyPanelLayout(CabeceraPanelLayout preview)
        {
            if (Context.Embedded) return CabeceraEdit.Refuse("El recálculo de claros se aplica a una cabecera suelta.");
            if (preview == null || !string.Equals(preview.Baseline, Json, StringComparison.Ordinal))
                return CabeceraEdit.Refuse("El borrador cambió. Vuelve a calcular la vista previa.");

            _config = Store.DeepCopy(preview.Frame);
            Normalize(_config, null);
            if (preview.SetsGeneralClear) _generatedHeight = Height;
            return CabeceraEdit.Done("Alzado recalculado. El alto del poste sigue en " + Inches(Height) + ".");
        }

        private bool TryPanelElevations(double first, double spacing, double minimum, out IReadOnlyList<double> suffix,
            out int regularCount, out string reason)
        {
            if (IsStructural)
            {
                return RackFrameConfigurationFactory.TryComputeStructuralElevations(Height, minimum, first, spacing,
                    out suffix, out regularCount, out reason);
            }

            if (first > Round(Height - RackFrameConfigurationFactory.PostTopRemate))
            {
                suffix = Array.Empty<double>();
                regularCount = 0;
                reason = "El claro solicitado no cabe con el remate y el alto actual del poste.";
                return false;
            }

            suffix = RackFrameConfigurationFactory.ComputeFormedElevations(Height, first, _config.PasoTroquel, spacing,
                RackFrameConfigurationFactory.PostTopRemate, out regularCount);
            reason = null;
            return true;
        }

        private void RebuildPanelLayout(RackFrameConfiguration next, IReadOnlyList<double> positions, int prefixCount, int regularPanels)
        {
            var existingPanels = Panels;
            var existingHorizontals = Ordered(_config);
            var standard = Standard();
            var normalArrangement = IsStructural ? StructuralTemplate?.DefaultArrangement : Template?.DefaultArrangement;
            next.Horizontals.Clear();
            next.BracingPanels.Clear();

            for (var i = 0; i < positions.Count; i++)
            {
                var horizontal = i < existingHorizontals.Count
                    ? CopyHorizontal(existingHorizontals[i])
                    : NewHorizontal(positions[i], existingHorizontals[0].ProfileId);
                horizontal.Id = "H" + (i + 1).ToString(CultureInfo.InvariantCulture);
                horizontal.Elevation = positions[i];
                next.Horizontals.Add(horizontal);
            }

            for (var i = 0; i < positions.Count - 1; i++)
            {
                var original = i < existingPanels.Count ? existingPanels[i] : null;
                var panel = original == null ? DefaultPanel() : CopyPanel(original);

                if (i >= regularPanels)
                {
                    panel.Arrangement = BracingPattern.NoBracing;
                }
                else if (i >= prefixCount && (original == null || IsStandardClosing(standard, original)))
                {
                    panel.Arrangement = normalArrangement ?? BracingPattern.SingleDiagonal;
                }

                panel.LowerHorizontalId = next.Horizontals[i].Id;
                panel.UpperHorizontalId = next.Horizontals[i + 1].Id;
                next.BracingPanels.Add(panel);
            }

            Normalize(next, null);
        }

        private static bool IsStandardClosing(RackFrameConfiguration standard, BracingPanel panel)
            => panel.Arrangement == BracingPattern.NoBracing && standard != null
                && StandardPanelAt(standard, panel.StartElevation, panel.EndElevation)?.Arrangement == BracingPattern.NoBracing;

        private IReadOnlyList<string> PanelLayoutChanges(IReadOnlyList<FrameHorizontal> before, RackFrameConfiguration next)
        {
            var changes = new List<string>();
            if (_config.PanelClear != next.PanelClear)
                changes.Add("Claro general: " + Inches(_config.PanelClear) + " → " + Inches(next.PanelClear) + ".");
            for (var i = 0; i < next.Horizontals.Count; i++)
            {
                var updated = next.Horizontals[i];
                if (i >= before.Count)
                    changes.Add(updated.Id + ": se agrega a " + Inches(updated.Elevation) + ".");
                else if (before[i].Elevation != updated.Elevation)
                    changes.Add(updated.Id + ": " + Inches(before[i].Elevation) + " → " + Inches(updated.Elevation) + ".");
            }

            foreach (var removed in before.Skip(next.Horizontals.Count))
                changes.Add(removed.Id + ": se elimina (estaba a " + Inches(removed.Elevation) + ").");

            for (var i = 0; i < next.BracingPanels.Count; i++)
            {
                var panel = next.BracingPanels[i];
                if (i >= PanelCount)
                    changes.Add(panel.PanelId + ": se agrega con claro de " + Inches(panel.ClearHeight) + ".");
                else if (_config.BracingPanels[i].Arrangement != panel.Arrangement)
                    changes.Add(panel.PanelId + ": " + ArrangementLabel(panel.Arrangement) + ".");
            }

            foreach (var removed in Panels.Skip(next.BracingPanels.Count))
                changes.Add(removed.PanelId + ": se elimina.");

            return changes.AsReadOnly();
        }
    }
}
