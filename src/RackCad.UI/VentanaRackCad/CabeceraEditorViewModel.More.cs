using System;
using System.Linq;
using RackCad.Application.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (T7cab-S9, CB-11): «Más» of a cabecera of its own, what only the classic configurator did: «Guardar en biblioteca…», with the page
    /// of the library as the other editors, and «Guardar como plantilla…», one more template of this computer in the file the classic
    /// configurator writes. Neither touches the drawing. A structural cabecera has none of them: the library and the templates are of formed ones.
    /// </summary>
    public sealed partial class CabeceraEditorViewModel
    {
        internal const string StructuralSaveText =
            "Una cabecera estructural atornillada no se guarda en la biblioteca ni como plantilla: se guarda en el dibujo.";

        private bool _moreOpen;
        private bool _templateSaveOpen;
        private string _newTemplateName = string.Empty;
        private Action<CabeceraEditorViewModel> _saveToLibrary;

        public bool IsMoreOpen
        {
            get => _moreOpen;
            set
            {
                if (SetProperty(ref _moreOpen, value)) RaiseMore();
            }
        }

        public string MoreItemStatus => _moreOpen ? "abierto" : "cerrado";

        public void ToggleMore()
        {
            if (IsEmbedded) return;
            IsTemplateSaveOpen = false;
            IsMoreOpen = !IsMoreOpen;
        }

        /// <summary>What «Guardar en biblioteca…» does with this editor (the window shows the page of the library); null when it is not offered.</summary>
        public Action<CabeceraEditorViewModel> SaveToLibraryAction
        {
            get => _saveToLibrary;
            set
            {
                _saveToLibrary = value;
                RaiseMore();
            }
        }

        /// <summary>Why the cabecera cannot be saved now, in the library or as a template; empty when it can.</summary>
        public string SaveBlockedText => _editor.IsStructural ? StructuralSaveText : LinkPendingText ?? string.Empty;

        /// <summary>The same with a value written and refused in a field, or null: asked at every save.</summary>
        public string SaveRefusal()
        {
            foreach (var field in _essentials.Concat(_panelFields).Concat(_connectionFields).Concat(_horizontalFields).Concat(_celosiaFields)
                         .Concat(_sideColumns.SelectMany(column => column.Fields)))
            {
                var (label, error) = field switch
                {
                    DynamicFieldItem number => (number.Label, number.Error),
                    SelectiveChoiceItem list => (list.Label, list.Error),
                    CabeceraCheckItem box => (box.Label, box.Error),
                    _ => (null, null),
                };
                if (!string.IsNullOrWhiteSpace(error))
                    return "No se puede guardar: «" + label + "» tiene un valor que no se aplicó (" + error.Trim().TrimEnd('.')
                           + "). Corrígelo o vuelve a escribir el que tenía.";
            }

            return SaveBlockedText.Length > 0 ? SaveBlockedText : null;
        }

        public void SaveToLibrary()
        {
            var refusal = IsEmbedded || _saveToLibrary == null ? "Aquí no se puede guardar en la biblioteca." : SaveRefusal();
            if (refusal != null)
            {
                Say(refusal, true);
                return;
            }

            IsMoreOpen = false;
            _saveToLibrary(this);
        }

        // ------------------------------------------------------------------ «Guardar como plantilla…» (CB-11)

        public bool IsTemplateSaveOpen { get => _templateSaveOpen; private set => SetProperty(ref _templateSaveOpen, value); }

        public string NewTemplateName { get => _newTemplateName; set => SetProperty(ref _newTemplateName, value ?? string.Empty); }

        public string TemplateSaveNote =>
            "Guarda en esta computadora la forma, los perfiles, el poste y la placa. No guarda los cambios de cada panel ni toca el dibujo.";

        public void OpenTemplateSave()
        {
            var refusal = IsEmbedded ? "Aquí no se puede guardar una plantilla." : SaveRefusal();
            if (refusal != null)
            {
                Say(refusal, true);
                return;
            }

            IsMoreOpen = false;
            NewTemplateName = Name.Trim();
            IsTemplateSaveOpen = true;
        }

        public void CancelTemplateSave() => IsTemplateSaveOpen = false;

        /// <summary>«Guardar plantilla»: a new own template, never over another one; the panel stays open while it is not saved.</summary>
        public void SaveAsTemplate()
        {
            if (!IsTemplateSaveOpen) return;
            var name = NewTemplateName.Trim();
            var refusal = SaveRefusal()
                ?? (name.Length == 0 ? "Escribe un nombre para la plantilla." : null)
                ?? (CabeceraTemplates.Load().Any(t => string.Equals(t.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase))
                    ? "Ya hay una plantilla «" + name + "»: escribe otro nombre." : null);
            if (refusal != null)
            {
                Say(refusal, true);
                return;
            }

            try
            {
                CabeceraTemplates.Save(RackFrameTemplateFactory.FromConfiguration(_editor.Snapshot(), "USER-" + Guid.NewGuid().ToString("N").Substring(0, 8), name));
            }
            catch (Exception ex)
            {
                Say("No se pudo guardar la plantilla: " + ex.Message, true);
                return;
            }

            IsTemplateSaveOpen = false;
            Say("Plantilla «" + name + "» guardada. Aparece en «Plantilla» de las cabeceras que abras desde ahora.", false);
        }

        private void RaiseMore()
        {
            OnPropertyChanged(nameof(IsMoreOpen));
            OnPropertyChanged(nameof(MoreItemStatus));
            OnPropertyChanged(nameof(SaveBlockedText));
        }
    }
}
