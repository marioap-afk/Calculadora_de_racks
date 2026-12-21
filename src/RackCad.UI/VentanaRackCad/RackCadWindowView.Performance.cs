using System.Windows;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-82: «Rendimiento» of the header opens its page, like «Ayuda» (RackCadWindowView.Utilities.cs).</summary>
    public partial class RackCadWindowView
    {
        private void OnPerformanceClick(object sender, RoutedEventArgs e) => Contained(() => _viewModel.ShowPerformance());
    }
}
