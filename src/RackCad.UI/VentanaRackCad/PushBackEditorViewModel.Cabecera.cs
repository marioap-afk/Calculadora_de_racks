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
    /// I-95: the cabeceras of a Push Back by module and line, what only the classic editor wrote: «Editar cabecera…» in the editor of cabeceras of
    /// the window, «Copiar a otras cabeceras…» (the origin and the destinations cabeceras × lines of the classic one), «Volver a la calculada»
    /// and the height of the derived post of a line. All of it is the draft: the drawing changes with «Actualizar».
    /// </summary>
    public sealed partial class PushBackEditorViewModel
    {
        internal const string CabeceraPendingText = "Aplica al borrador los cambios de la cabecera que tienes abierta, o ciérrala sin ellos.";

        private string _cabeceraModule;
        private int _cabeceraLine;
        private IReadOnlyList<SelectiveChoiceItem> _cabeceraChoices = Array.Empty<SelectiveChoiceItem>();
        private IReadOnlyList<DynamicFieldItem> _cabeceraFields = Array.Empty<DynamicFieldItem>();
        private CabeceraEditorViewModel _embeddedCabecera;

        /// <summary>«Cabecera» and «Línea»: the physical cabecera the buttons write.</summary>
        public IReadOnlyList<SelectiveChoiceItem> CabeceraChoices => _cabeceraChoices;

        /// <summary>The height of the derived post of the line chosen.</summary>
        public IReadOnlyList<DynamicFieldItem> CabeceraFields => _cabeceraFields;

        private PushBackCabeceraAt Chosen => new PushBackCabeceraAt(_cabeceraModule, _cabeceraLine);

        public bool CanEditCabecera => CanEdit && _cabeceraModule != null && _draft.CabeceraLines().Contains(_cabeceraLine);

        public bool CanResetCabecera => CanEdit && _draft.ModuleRows().Any(row => row.ModuleId == _cabeceraModule && row.IsCustomHeader);

        public bool CanSpreadDerivedPost => CanEdit && _draft.CabeceraLines().Count > 1;

        public string CabeceraState => _cabeceraModule == null ? "El rack no tiene cabeceras que editar."
            : _draft.CabeceraLabel(Chosen) + ": " + (_draft.HasCustomCabecera(Chosen) ? "personalizada." : "calculada.");

        /// <summary>The editor of a cabecera, open in the place of the rack; null when the rack is shown.</summary>
        public CabeceraEditorViewModel EmbeddedCabecera => _embeddedCabecera;

        internal bool CabeceraPending => _embeddedCabecera?.IsDirty == true;

        // One line of Rebuild: what was chosen stays while it exists.
        private void RebuildCabeceras()
        {
            var rows = _draft.CabeceraRows();
            var lines = _draft.CabeceraLines();
            if (rows.All(row => row.ModuleId != _cabeceraModule)) _cabeceraModule = rows.FirstOrDefault()?.ModuleId;
            if (!lines.Contains(_cabeceraLine)) _cabeceraLine = lines.Count > 0 ? lines[0] : 0;
            var line = _cabeceraLine;
            MergeChoices(ref _cabeceraChoices, new[]
            {
                new SelectiveChoiceItem("cabModule", "Cabecera", rows.Select(row => new SelectiveChoiceOption(row.ModuleId, row.Label)).ToList(), _cabeceraModule, string.Empty, value =>
                {
                    _cabeceraModule = value;
                    RebuildCabeceras();
                    return null;
                }),
                new SelectiveChoiceItem("cabLine", "Línea", lines.Select(l => new SelectiveChoiceOption(LineKey(l), "Línea " + LineKey(l + 1))).ToList(), LineKey(line), string.Empty, value =>
                {
                    _cabeceraLine = int.Parse(value, CultureInfo.InvariantCulture);
                    RebuildCabeceras();
                    return null;
                }),
            }, nameof(CabeceraChoices));
            Merge(ref _cabeceraFields, new[]
            {
                // The key has the line: a text not confirmed in one never goes to the other.
                new DynamicFieldItem("derivedLine:" + LineKey(line), "Altura del poste derivado en esta línea", "in",
                    _draft.DerivedPostHeightAt(line) is { } height ? Num(height) : string.Empty, "Vacía, la del rack.", text =>
                    {
                        double? value = null;
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            if (!UiSupport.TryNum(text, out var number) || number <= 0.0) return "La altura debe ser un número mayor que cero, o vacía para la del rack.";
                            value = number;
                        }

                        return Apply(() => Refuse(_draft.SetDerivedPostHeight(new[] { line }, value)), null, refusalOnThrow: true);
                    }, !CanEdit || lines.Count == 0),
            }, nameof(CabeceraFields));
            RaiseCabecera();
        }

        private static string LineKey(int line) => line.ToString(CultureInfo.InvariantCulture);

        private void RaiseCabecera()
        {
            OnPropertyChanged(nameof(CanEditCabecera));
            OnPropertyChanged(nameof(CanResetCabecera));
            OnPropertyChanged(nameof(CanSpreadDerivedPost));
            OnPropertyChanged(nameof(CabeceraState));
        }

        /// <summary>«Editar cabecera…» of the cabecera and the line chosen.</summary>
        public void EditCabecera()
        {
            if (!CanEdit)
            {
                Say(WritingText, error: true);
                return;
            }

            var at = Chosen;
            var seed = CanEditCabecera ? _draft.CabeceraSeed(at) : null;
            if (seed == null)
            {
                Say("Esa cabecera no se puede editar: el rack no la tiene en su última forma válida.", error: true);
                return;
            }

            CabeceraDraftEditor draft;
            try
            {
                draft = new CabeceraDraftEditor(seed, _draft.Catalog, CabeceraTemplates.Load(), _draft.CabeceraContext(at));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                Say("No se pudo abrir la cabecera: " + ex.Message, error: true);
                return;
            }

            CloseCabecera();
            _embeddedCabecera = CabeceraEditorViewModel.Embedded(draft, new CabeceraHost(this, at), _draft.HasCustomCabecera(at));
            _embeddedCabecera.PropertyChanged += OnCabeceraChanged;
            OnPropertyChanged(nameof(EmbeddedCabecera));
        }

        /// <summary>«Volver a la calculada» of the cabecera chosen, in all its lines.</summary>
        public void ResetCabecera()
        {
            if (!CanResetCabecera) return;
            var id = _cabeceraModule;
            if (Apply(() => Refuse(_draft.ResetCabecera(id)), null, refusalOnThrow: true) == null)
                Say("La cabecera vuelve a la calculada, en todas sus líneas, en el borrador. El dibujo cambia con «Actualizar».", error: false);
        }

        /// <summary>«Poner esta altura en todas las líneas»: the derived post of the line chosen, also when it is the one of the rack.</summary>
        public void SpreadDerivedPost()
        {
            if (!CanSpreadDerivedPost) return;
            var height = _draft.DerivedPostHeightAt(_cabeceraLine);
            if (Apply(() => Refuse(_draft.SetDerivedPostHeight(_draft.CabeceraLines(), height)), null, refusalOnThrow: true) == null)
                Say(height.HasValue ? "El poste derivado mide " + Num(height.Value) + " in en todas las líneas del borrador." : "El poste derivado usa la altura del rack en todas las líneas del borrador.", error: false);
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

        private CabeceraHostAnswer WriteCabecera(PushBackCabeceraAt at, RackFrameConfiguration cabecera, IReadOnlyList<PushBackCabeceraAt> copies)
        {
            var error = Apply(() => Refuse(_draft.WriteCabecera(cabecera, copies.Prepend(at).ToList())), null, refusalOnThrow: true);
            if (error != null) return CabeceraHostAnswer.Refuse(error);
            var text = _draft.CabeceraLabel(at) + (copies.Count == 0 ? " aplicada al borrador."
                : copies.Count == 1 ? " aplicada y copiada a otra cabecera, con el largo de su módulo."
                : " aplicada y copiada a otras " + LineKey(copies.Count) + " cabeceras, cada una con el largo de su módulo.") + " El dibujo cambia con «Actualizar».";
            CloseCabecera();
            Say(text, error: false);
            return CabeceraHostAnswer.Done(text);
        }

        /// <summary>The rack that holds the embedded cabecera of one module and line.</summary>
        private sealed class CabeceraHost : ICabeceraEditorHost
        {
            private readonly PushBackEditorViewModel _owner;
            private readonly PushBackCabeceraAt _at;
            private readonly Dictionary<string, PushBackCabeceraAt> _places = new(StringComparer.Ordinal);

            public CabeceraHost(PushBackEditorViewModel owner, PushBackCabeceraAt at)
            {
                _owner = owner;
                _at = at;
                var targets = new List<CabeceraCopyTarget>();
                foreach (var row in owner._draft.CabeceraRows())
                {
                    foreach (var line in owner._draft.CabeceraLines())
                    {
                        var place = new PushBackCabeceraAt(row.ModuleId, line);
                        if (place == at) continue;
                        var key = LineKey(line) + "|" + row.ModuleId;
                        _places[key] = place;
                        targets.Add(new CabeceraCopyTarget(key, row.Label + " · Línea " + LineKey(line + 1)));
                    }
                }

                CopyTargets = targets;
            }

            public string HostName => string.IsNullOrWhiteSpace(_owner.Name) ? "Push Back" : _owner.Name.Trim();

            public string Title => _owner._draft.CabeceraLabel(_at);

            public string CopyLabel => "Copiar a otras cabeceras…";

            public string CopyNote => "Cada copia toma el largo de su módulo y el peralte del rack; si un destino no vale, no se copia nada.";

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets { get; }

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => _owner.WriteCabecera(_at, cabecera, Array.Empty<PushBackCabeceraAt>());

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force)
                => targets == null || targets.Count == 0 ? CabeceraHostAnswer.Refuse("Elige al menos un destino.")
                    : _owner.WriteCabecera(_at, cabecera, targets.Select(t => _places[t.Key]).ToList());

            public void Back() => _owner.CloseCabecera();
        }
    }
}
