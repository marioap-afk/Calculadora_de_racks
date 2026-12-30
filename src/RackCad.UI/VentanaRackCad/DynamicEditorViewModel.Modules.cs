using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95: one module of a Dinámico, what only the classic editor wrote: its length, its type, its cabecera («Editar cabecera…», in the editor of
    /// cabeceras of the window, in the place of the rack, as in Selectivo), «Copiar a otros módulos…» and «Volver a la calculada». All of it is the
    /// draft of the rack: the drawing changes with «Actualizar».
    /// </summary>
    public sealed partial class DynamicEditorViewModel
    {
        internal const string CabeceraPendingText = "Aplica al borrador los cambios de la cabecera que tienes abierta, o ciérrala sin ellos.";
        private const string HeaderKind = "cabecera";
        private const string SeparatorKind = "separador";

        private string _moduleId;
        private IReadOnlyList<SelectiveChoiceItem> _moduleChoices = Array.Empty<SelectiveChoiceItem>();
        private IReadOnlyList<DynamicFieldItem> _moduleFields = Array.Empty<DynamicFieldItem>();
        private CabeceraEditorViewModel _embeddedCabecera;

        /// <summary>«Módulo» (the one written below) and its «Tipo».</summary>
        public IReadOnlyList<SelectiveChoiceItem> ModuleChoices => _moduleChoices;

        /// <summary>«Largo» of the module chosen.</summary>
        public IReadOnlyList<DynamicFieldItem> ModuleFields => _moduleFields;

        public bool CanEditModuleCabecera => CanEdit && _editor.ModuleOf(_moduleId)?.IsHeader == true;

        public bool CanResetModuleCabecera => CanEdit && _editor.HasCustomCabecera(_moduleId);

        /// <summary>The editor of the cabecera of a module, open in the place of the rack; null when the rack is shown.</summary>
        public CabeceraEditorViewModel EmbeddedCabecera => _embeddedCabecera;

        internal bool CabeceraPending => _embeddedCabecera?.IsDirty == true;

        // One line of Rebuild: the module chosen stays while it exists; else, the first one.
        private void RebuildModuleFields()
        {
            var modules = _editor.System?.Modules;
            if (_editor.ModuleOf(_moduleId) == null) _moduleId = modules?.FirstOrDefault()?.ModuleId;
            var module = _editor.ModuleOf(_moduleId);
            var options = modules?.Select(m => new SelectiveChoiceOption(m.ModuleId, _editor.ModuleLabel(m.ModuleId) + " · " + (m.IsHeader ? "Cabecera" : "Separador"))).ToList()
                          ?? new List<SelectiveChoiceOption>();
            var next = new[]
            {
                new SelectiveChoiceItem("module", "Módulo", options, _moduleId, string.Empty, value =>
                {
                    _moduleId = value;
                    RebuildModuleFields();
                    return null;
                }),
                new SelectiveChoiceItem("moduleKind", "Tipo", new[] { new SelectiveChoiceOption(HeaderKind, "Cabecera"), new SelectiveChoiceOption(SeparatorKind, "Separador") },
                    module?.IsHeader == true ? HeaderKind : SeparatorKind, string.Empty, value => WriteModule(_editor.ModuleOf(_moduleId)?.Length ?? 0.0, value == HeaderKind),
                    !CanEdit || module == null),
            };
            if (SelectiveChoiceItem.RefreshList(ref _moduleChoices, next)) OnPropertyChanged(nameof(ModuleChoices));
            Merge(ref _moduleFields, new[]
            {
                // The key has the module: a text not confirmed in one never goes to the other.
                new DynamicFieldItem("moduleLength:" + _moduleId, "Largo", "in", module == null ? string.Empty : Num(module.Length), string.Empty, text =>
                {
                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var length) || !(length > 0.0) || !double.IsFinite(length))
                        return "Escribe un largo mayor que cero.";
                    var now = _editor.ModuleOf(_moduleId);
                    return now == null ? "Ese módulo ya no existe en el rack." : WriteModule(length, now.IsHeader);
                }, !CanEdit || module == null),
            }, nameof(ModuleFields));
            OnPropertyChanged(nameof(CanEditModuleCabecera));
            OnPropertyChanged(nameof(CanResetModuleCabecera));
        }

        private string WriteModule(double length, bool header)
        {
            var id = _moduleId;
            return Apply(() => { }, null, () => _editor.WriteModule(id, length, header));
        }

        /// <summary>«Editar cabecera…» of the module chosen.</summary>
        public void EditModuleCabecera()
        {
            if (!CanEdit)
            {
                Say(WritingText, error: true);
                return;
            }

            var id = _moduleId;
            var seed = _editor.CabeceraSeed(id);
            if (seed == null)
            {
                Say("Elige un módulo que sea una cabecera.", error: true);
                return;
            }

            CabeceraDraftEditor draft;
            try
            {
                draft = new CabeceraDraftEditor(seed, _editor.Catalog, CabeceraTemplates.Load(), _editor.CabeceraContext(id));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                Say("No se pudo abrir la cabecera de " + _editor.ModuleLabel(id) + ": " + ex.Message, error: true);
                return;
            }

            CloseCabecera();
            _embeddedCabecera = CabeceraEditorViewModel.Embedded(draft, new ModuleHost(this, id), _editor.HasCustomCabecera(id));
            _embeddedCabecera.PropertyChanged += OnCabeceraChanged;
            OnPropertyChanged(nameof(EmbeddedCabecera));
        }

        /// <summary>«Volver a la calculada» of the module chosen.</summary>
        public void ResetModuleCabecera()
        {
            if (!CanResetModuleCabecera) return;
            var id = _moduleId;
            if (Apply(() => { }, null, () => _editor.ResetCabecera(id)) == null)
                Say("La cabecera de " + _editor.ModuleLabel(id) + " vuelve a la calculada en el borrador. El dibujo cambia con «Actualizar».", error: false);
        }

        private void CloseCabecera()
        {
            if (_embeddedCabecera == null) return;
            _embeddedCabecera.PropertyChanged -= OnCabeceraChanged;
            _embeddedCabecera = null;
            OnPropertyChanged(nameof(EmbeddedCabecera));
            RefreshDirty();
            RaiseState();
        }

        private void OnCabeceraChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(CabeceraEditorViewModel.IsDirty)) return;
            RefreshDirty();
            RaiseState();
        }

        private CabeceraHostAnswer WriteCabecera(string moduleId, RackFrameConfiguration cabecera, IReadOnlyList<string> copies)
        {
            string notice = null;
            var error = Apply(() => { }, null, () => _editor.WriteCabecera(moduleId, cabecera, copies, out notice));
            if (error != null) return CabeceraHostAnswer.Refuse(error);

            var text = "Cabecera de " + _editor.ModuleLabel(moduleId) + (copies == null || copies.Count == 0 ? " aplicada al borrador."
                           : " aplicada y copiada a " + string.Join(", ", copies.Select(_editor.ModuleLabel)) + ", cada una con el largo de su módulo.")
                       + (notice == null ? string.Empty : " " + notice) + " El dibujo cambia con «Actualizar».";
            CloseCabecera();
            Say(text, error: false);
            return CabeceraHostAnswer.Done(text);
        }

        /// <summary>The rack that holds the embedded cabecera of one module.</summary>
        private sealed class ModuleHost : ICabeceraEditorHost
        {
            private readonly DynamicEditorViewModel _owner;
            private readonly string _moduleId;

            public ModuleHost(DynamicEditorViewModel owner, string moduleId)
            {
                _owner = owner;
                _moduleId = moduleId;
                CopyTargets = owner._editor.System.Modules.Where(m => m.IsHeader && m.ModuleId != moduleId)
                    .Select(m => new CabeceraCopyTarget(m.ModuleId, owner._editor.ModuleLabel(m.ModuleId))).ToList();
            }

            public string HostName => string.IsNullOrWhiteSpace(_owner.Name) ? "Dinámico" : _owner.Name.Trim();

            public string Title => "Cabecera de " + _owner._editor.ModuleLabel(_moduleId);

            public string CopyLabel => "Copiar a otros módulos…";

            public string CopyNote => "Cada copia toma el largo de su módulo y el peralte del rack; si un destino no vale, no se copia nada.";

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets { get; }

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => _owner.WriteCabecera(_moduleId, cabecera, null);

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force)
                => targets == null || targets.Count == 0 ? CabeceraHostAnswer.Refuse("Elige al menos un destino.")
                    : _owner.WriteCabecera(_moduleId, cabecera, targets.Select(t => t.Key).ToList());

            public void Back() => _owner.CloseCabecera();
        }
    }
}
