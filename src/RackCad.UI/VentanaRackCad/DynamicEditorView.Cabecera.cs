using System.Windows;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-95: the editor of the cabecera of a module takes the place of the one of the rack while it is open, as in Selectivo.</summary>
    public partial class DynamicEditorView
    {
        private object _rackContent;

        /// <summary>The view of the editor of cabeceras now shown in place of the rack; null when the rack is shown.</summary>
        internal CabeceraEditorView CabeceraView { get; private set; }

        private void WireCabecera()
        {
            _rackContent = Content;
            _viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DynamicEditorViewModel.EmbeddedCabecera)) Contained(ShowCabecera);
            };
            ShowCabecera();
        }

        private void ShowCabecera()
        {
            var cabecera = _viewModel.EmbeddedCabecera;
            if (cabecera != null && CabeceraView?.ViewModel == cabecera) return;
            CabeceraView = cabecera == null ? null : new CabeceraEditorView(cabecera);
            Content = CabeceraView ?? _rackContent;
        }

        private void OnEditModuleCabeceraClick(object sender, RoutedEventArgs e) => Contained(_viewModel.EditModuleCabecera);

        private void OnResetModuleCabeceraClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ResetModuleCabecera);
    }
}
