using System.Windows;

namespace RackCad.UI.VentanaRackCad
{
    // I-84 (ID26): the gestures of the library of variables; every rule is the view-model's.
    public partial class VariablesPageView
    {
        private void OnExportVariablesClick(object sender, RoutedEventArgs e) => Contained(_viewModel.BeginExport);

        private void OnExportSaveClick(object sender, RoutedEventArgs e) => Contained(_viewModel.SaveExport);

        private void OnImportVariablesClick(object sender, RoutedEventArgs e) => Contained(_viewModel.BeginImport);

        private void OnImportConfirmClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ConfirmImport);

        private void OnLibraryCancelClick(object sender, RoutedEventArgs e) => Contained(_viewModel.CancelLibrary);
    }
}
