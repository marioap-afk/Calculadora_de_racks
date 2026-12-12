using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The view of the page «Plantillas de dibujo» (I-76). It only passes the gestures of the user to the view-model; «Modificar cabecera…» shows
    /// the editor of cabeceras of the window in place of the page. Every failure is contained and said in the message of the page.
    /// </summary>
    public partial class TemplatesPageView : UserControl
    {
        private readonly TemplatesPageViewModel _viewModel;

        public TemplatesPageView(TemplatesPageViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            viewModel.PropertyChanged += OnPageChanged;
            ShowCabecera();
        }

        public TemplatesPageViewModel ViewModel => _viewModel;

        /// <summary>The editor of cabeceras now shown in place of the page; null when the page is shown.</summary>
        internal CabeceraEditorView CabeceraView => CabeceraHost.Content as CabeceraEditorView;

        private void OnPageChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName)) Contained(ShowCabecera);
        }

        private void ShowCabecera()
        {
            var cabecera = _viewModel.Cabecera;
            if (!ReferenceEquals(CabeceraView?.ViewModel, cabecera)) CabeceraHost.Content = cabecera == null ? null : new CabeceraEditorView(cabecera);
            PagePanel.Visibility = cabecera == null ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnNewClick(object sender, RoutedEventArgs e) => AskName(_viewModel.AskNew);

        private void OnRenameClick(object sender, RoutedEventArgs e) => AskName(_viewModel.AskRename);

        private void OnDuplicateClick(object sender, RoutedEventArgs e) => AskName(_viewModel.AskDuplicate);

        private void AskName(Action ask) => Contained(() =>
        {
            ask();
            if (!_viewModel.IsAskingName) return;
            UpdateLayout(); // the box is shown now: only a visible one takes the focus
            QuestionNameBox.Focus();
            QuestionNameBox.SelectAll();
        });

        private void OnDeleteClick(object sender, RoutedEventArgs e) => Contained(_viewModel.AskDelete);

        private void OnUpdateClick(object sender, RoutedEventArgs e) => Contained(_viewModel.AskUpdate);

        private void OnDiscardClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Discard);

        private void OnModifyClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Modify);

        private void OnBackClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ShowList);

        private void OnReadClick(object sender, RoutedEventArgs e) => Contained(_viewModel.RequestRead);

        private void OnConfirmClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Confirm);

        private void OnCancelClick(object sender, RoutedEventArgs e) => Contained(_viewModel.CancelQuestion);

        private void OnQuestionKeyDown(object sender, KeyEventArgs e) => Contained(() =>
        {
            if (e.Key != Key.Enter && e.Key != Key.Escape) return;
            e.Handled = true;
            if (e.Key == Key.Enter) _viewModel.Confirm();
            else _viewModel.CancelQuestion();
        });

        private void OnOpenTemplateClick(object sender, RoutedEventArgs e)
            => Contained(() => _viewModel.Open(((sender as FrameworkElement)?.DataContext as TemplateRowItem)?.Id));

        private void OnOpenRackClick(object sender, RoutedEventArgs e)
            => Contained(() => _viewModel.OpenRack(((sender as FrameworkElement)?.DataContext as TemplateUseItem)?.RackId));

        private void Contained(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _viewModel.Say("La página tuvo un fallo contenido: " + ex.Message, true);
            }
        }
    }
}
