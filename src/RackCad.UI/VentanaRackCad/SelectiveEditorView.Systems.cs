using System.Windows;
using System.Windows.Input;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-76: the buttons of the section «Plantilla» of the inspector (frente and level templates).</summary>
    public partial class SelectiveEditorView
    {
        private void OnMakeSystemTemplateClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            CommitFocusedText();
            var kind = (sender as FrameworkElement)?.Tag as string == "Nivel" ? DrawingSystemTemplateKind.Nivel : DrawingSystemTemplateKind.Frente;
            _viewModel.AskMakeSystemTemplate(kind);
            if (!_viewModel.IsMakingSystemTemplate) return;
            MakeSystemTemplatePanel.BringIntoView();
            NewSystemNameBox.Focus();
        });

        private void OnSeeSystemTemplateClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            CommitFocusedText();
            _viewModel.SeeSystemTemplate();
        });

        private void OnConfirmSystemTemplateClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ConfirmMakeSystemTemplate);

        private void OnCancelSystemTemplateClick(object sender, RoutedEventArgs e) => Contained(_viewModel.CancelMakeSystemTemplate);

        private void OnNewSystemKeyDown(object sender, KeyEventArgs e) => Contained(() =>
        {
            if (e.Key != Key.Enter && e.Key != Key.Escape) return;
            e.Handled = true;
            if (e.Key == Key.Enter) _viewModel.ConfirmMakeSystemTemplate();
            else _viewModel.CancelMakeSystemTemplate();
        });
    }
}
