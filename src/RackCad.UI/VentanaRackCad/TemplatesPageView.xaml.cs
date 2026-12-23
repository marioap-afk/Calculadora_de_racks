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
            OwnRadioGroups();
            DataContext = viewModel;
            viewModel.PropertyChanged += OnPageChanged;
            ShowCabecera();
        }

        public TemplatesPageViewModel ViewModel => _viewModel;

        /// <summary>The name that the groups of options of this view end with: no other view has it.</summary>
        internal string RadioGroupScope { get; } = "-" + Guid.NewGuid().ToString("N");

        // WPF groups the radio buttons by GroupName among all those of one visual root, and a view that is in no window has none (null): the
        // window keeps one view per drawing, so the view of a drawing that is left and the new view of the drawing that comes back are both
        // out of the window for a moment, and their options «Dejar su copia» / «Cambiarla por otra» would uncheck each other through their two
        // pages without end (stack overflow: AutoCAD closes, I-76). Each view groups its options under names of its own.
        private void OwnRadioGroups()
        {
            foreach (var radio in new[]
                     {
                         DeleteKeepOption, DeleteReplaceOption, SystemDeleteKeepOption, SystemDeleteReplaceOption, FixedHeightOption,
                         EachPostHeightOption, RackPostPeralteOption, OwnPostPeralteOption,
                     })
            {
                radio.GroupName += RadioGroupScope;
            }
        }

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

        // ------------------------------------------------------------------ I-76: the frente and level templates

        private void OnNewFrenteClick(object sender, RoutedEventArgs e) => AskSystemName(() => _viewModel.AskNewSystem(RackCad.Domain.Systems.Selective.DrawingSystemTemplateKind.Frente));

        private void OnNewNivelClick(object sender, RoutedEventArgs e) => AskSystemName(() => _viewModel.AskNewSystem(RackCad.Domain.Systems.Selective.DrawingSystemTemplateKind.Nivel));

        private void OnSystemRenameClick(object sender, RoutedEventArgs e) => AskSystemName(_viewModel.Systems.AskRename);

        private void OnSystemDuplicateClick(object sender, RoutedEventArgs e) => AskSystemName(_viewModel.Systems.AskDuplicate);

        private void AskSystemName(Action ask) => Contained(() =>
        {
            ask();
            if (!_viewModel.Systems.IsAskingName) return;
            UpdateLayout(); // the box is shown now: only a visible one takes the focus
            SystemQuestionNameBox.Focus();
            SystemQuestionNameBox.SelectAll();
        });

        private void OnSystemDeleteClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.AskDelete);

        private void OnSystemUpdateClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.AskUpdate);

        private void OnSystemDiscardClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.Discard);

        private void OnSystemConfirmClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.Confirm);

        private void OnSystemCancelClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.CancelQuestion);

        private void OnSystemQuestionKeyDown(object sender, KeyEventArgs e) => Contained(() =>
        {
            if (e.Key != Key.Enter && e.Key != Key.Escape) return;
            e.Handled = true;
            if (e.Key == Key.Enter) _viewModel.Systems.Confirm();
            else _viewModel.Systems.CancelQuestion();
        });

        private void OnOpenSystemClick(object sender, RoutedEventArgs e)
            => Contained(() => _viewModel.OpenSystem(((sender as FrameworkElement)?.DataContext as TemplateRowItem)?.Id));

        private void OnOpenBeamClick(object sender, RoutedEventArgs e) // I-88
            => Contained(() => _viewModel.OpenBeam(((sender as FrameworkElement)?.DataContext as TemplateRowItem)?.Id));

        private void OnOpenColumnClick(object sender, RoutedEventArgs e) // I-88
            => Contained(() => _viewModel.OpenColumn(((sender as FrameworkElement)?.DataContext as TemplateRowItem)?.Id));

        private void OnOpenFrameClick(object sender, RoutedEventArgs e) // I-88
            => Contained(() => _viewModel.OpenFrame(((sender as FrameworkElement)?.DataContext as TemplateRowItem)?.Id));

        private void OnAddLevelClick(object sender, RoutedEventArgs e) => Contained(_viewModel.Systems.AddLevel);

        private void OnRemoveLevelClick(object sender, RoutedEventArgs e)
            => Contained(() =>
            {
                if ((sender as FrameworkElement)?.DataContext is SystemLevelRow row) _viewModel.Systems.RemoveLevel(row.Index);
            });

        private void OnLinkedFieldFailed(object sender, Exception ex) => _viewModel.Systems.FailLink(ex);

        // A box of the table of a template, or above it (I-74 Lote 24): Enter writes its value, as leaving it does.
        private void OnCellKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            CommitCell(sender);
        }

        private void OnCellLostFocus(object sender, RoutedEventArgs e) => CommitCell(sender);

        private void CommitCell(object sender) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is DynamicFieldItem field) field.Commit();
        });

        // «Desvincular» in the line under a row: the number of the cell stays with the value in force.
        private void OnCellUnlinkClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is TemplateCellItem cell) cell.Linked?.Unlink();
        });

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
