using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    public sealed partial class CabeceraEditorViewModel
    {
        private string _generalClearInput;
        private string _panelLayoutClearInput;
        private int? _panelLayoutInputIndex;

        public string GeneralClearInput
        {
            get => _generalClearInput ?? CabeceraDraftEditor.Num(_editor.Configuration.PanelClear);
            set => SetProperty(ref _generalClearInput, value);
        }

        public string PanelLayoutClearInput
        {
            get
            {
                var index = PanelLayoutIndex();
                return index.HasValue
                    ? _panelLayoutInputIndex == index && _panelLayoutClearInput != null
                        ? _panelLayoutClearInput
                        : CabeceraDraftEditor.Num(PanelClear(index.Value))
                    : string.Empty;
            }
            set
            {
                _panelLayoutInputIndex = PanelLayoutIndex();
                SetProperty(ref _panelLayoutClearInput, value);
            }
        }

        public bool HasPanelLayoutSelection => IsStandalone && PanelLayoutIndex().HasValue;

        public void PreviewGeneralClear() => PreviewPanelLayout(GeneralClearInput, null);

        public void PreviewPanelClear()
        {
            if (PanelLayoutIndex() is int index) PreviewPanelLayout(PanelLayoutClearInput, index);
        }

        private int? PanelLayoutIndex()
            => _selection.Count == 1 && _selection[0].Panel ? _selection[0].Index : (int?)null;

        private void PreviewPanelLayout(string text, int? panelIndex)
        {
            if (!IsStandalone || !CanEdit) return;
            if (!TryNumber(text, out var clear))
            {
                Say("Escribe un claro en pulgadas.", true);
                return;
            }

            var result = _editor.PreviewPanelLayout(clear, panelIndex, out var preview);
            if (!result.Applied)
            {
                Say(result.Error, true);
                return;
            }

            if (preview.Changes.Count == 0)
            {
                Say("El alzado ya coincide con ese claro.", false);
                return;
            }

            var scope = panelIndex.HasValue ? "P" + (panelIndex.Value + 1) + " y los paneles superiores" : "Todos los paneles";
            ShowRegeneration(() =>
            {
                var applied = _editor.ApplyPanelLayout(preview);
                if (applied.Applied)
                {
                    _generalClearInput = null;
                    _panelLayoutClearInput = null;
                }
                return applied;
            }, "Vista previa del recálculo", "Aplicar recálculo", scope + ". El alto sigue en " + CabeceraDraftEditor.Inches(_editor.Height) + ".",
                preview.Changes, keepSelection: true);
        }
    }
}
