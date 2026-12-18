using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Editar cabecera…»: a cabecera of the mezzanine in the editor of cabeceras of the window, in place of the page, as the one of a drawing template. What is applied
    /// is the recipe of every post that uses it: each line gives it its depth and, with the automatic height, the last floor its height.
    /// </summary>
    public sealed partial class MezzaninePageViewModel
    {
        private CabeceraEditorViewModel _cabecera;

        /// <summary>The editor shown in place of the page; null with the page.</summary>
        public CabeceraEditorViewModel Cabecera => _cabecera;

        private void EditCabecera(string id)
        {
            var frame = _rack.Frames.FirstOrDefault(one => one.Id == id);
            if (frame == null) return;
            CabeceraDraftEditor draft;
            try
            {
                var depth = Racks.FirstOrDefault(line => line.FrameId == id)?.Depth ?? _rack.Depth;
                draft = new CabeceraDraftEditor(MezzanineFrames.Build(frame, MezzanineRules.HeightOf(frame, Assembly.Height), depth, _rack.PostPeralte, Catalog), Catalog, CabeceraTemplates.Load(),
                    new CabeceraDraftContext(
                        Embedded: true,
                        LockedDepth: depth,
                        DepthOrigin: "La pone cada línea del mezzanine, en la pestaña «Mezzanine».",
                        LockedPostPeralte: _rack.PostPeralte,
                        PostPeralteOrigin: "Es el de todos los postes del mezzanine, en «Postes y cabeceras».",
                        Where: "«" + frame.Name + "»",
                        RackConstruction: FrameConstruction.Formed,
                        HeightOrigin: frame.AutoHeight ? "Es la altura automática. Si la cambias, la cabecera deja de usarla." : null));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                Say("No se pudo abrir la cabecera: " + ex.Message, failed: true);
                return;
            }

            SetCabecera(CabeceraEditorViewModel.Embedded(draft, new CabeceraHost(this, frame), wasCustom: frame.Recipe != null));
        }

        private void CloseCabecera()
        {
            if (_cabecera != null) SetCabecera(null);
        }

        private void SetCabecera(CabeceraEditorViewModel cabecera)
        {
            if (_cabecera != null) _cabecera.PropertyChanged -= OnCabeceraChanged;
            _cabecera = cabecera;
            if (_cabecera != null) _cabecera.PropertyChanged += OnCabeceraChanged;
            OnPropertyChanged(nameof(Cabecera));
            RaiseDoor();
        }

        private void OnCabeceraChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CabeceraEditorViewModel.IsDirty)) RaiseDoor();
        }

        private CabeceraHostAnswer TakeCabecera(string id, RackFrameConfiguration cabecera)
        {
            var frame = _rack.Frames.FirstOrDefault(one => one.Id == id);
            if (frame == null) return CabeceraHostAnswer.Refuse("Esa cabecera ya no está en el mezzanine.");
            if (_cabecera?.Editor.OutputBlockedReason is string blocked) return CabeceraHostAnswer.Refuse("La cabecera no se puede usar así: " + blocked);
            SetCabecera(null);
            var isSameHeight = Math.Abs(cabecera.Height - MezzanineRules.HeightOf(frame, Assembly.Height)) < 0.001;
            Change(rack => MezzanineEditing.WithFrame(rack, id, one => one with
            {
                Recipe = cabecera,
                AutoHeight = one.AutoHeight && isSameHeight,
                Height = isSameHeight ? one.Height : cabecera.Height,
            }));
            Say("Cambios aplicados a «" + frame.Name + "».", failed: false);
            return CabeceraHostAnswer.Done(_status);
        }

        /// <summary>The cabecera of the mezzanine that is open in the editor.</summary>
        private sealed class CabeceraHost : ICabeceraEditorHost
        {
            private readonly MezzaninePageViewModel _owner;
            private readonly string _id;

            public CabeceraHost(MezzaninePageViewModel owner, MezzanineFrame frame)
            {
                _owner = owner;
                _id = frame.Id;
                HostName = frame.Name;
            }

            public bool IsTemplate => true; // the recipe of many posts, not the cabecera of one

            public (string Badge, string Owner, string Reach) TemplateWords => ("Para sus postes", "la lista de cabeceras", "el dibujo cambia con «Actualizar» del mezzanine.");

            public string HostName { get; }

            public string Title => "Cabecera del mezzanine";

            public string CopyLabel => string.Empty;

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets => Array.Empty<CabeceraCopyTarget>();

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => _owner.TakeCabecera(_id, cabecera);

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force) =>
                CabeceraHostAnswer.Refuse("Esta cabecera ya vale para todos los postes que la usan.");

            public void Back() => _owner.SetCabecera(null);
        }
    }
}
