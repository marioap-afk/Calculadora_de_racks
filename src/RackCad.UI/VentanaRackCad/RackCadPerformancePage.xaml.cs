using System;
using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The page «Rendimiento» of the RackCad window (I-82). It passes its gestures to <see cref="RackCadPerformancePageViewModel"/>; a failure is
    /// contained and said in the message of the page's outcome, never thrown to AutoCAD.
    /// </summary>
    public partial class RackCadPerformancePage : UserControl
    {
        public RackCadPerformancePage()
        {
            InitializeComponent();
        }

        private RackCadPerformancePageViewModel Page => DataContext as RackCadPerformancePageViewModel;

        private void OnAnalyzeClick(object sender, RoutedEventArgs e) => Contained(page => page.Analyze());

        private void OnLightenClick(object sender, RoutedEventArgs e) => Contained(page => page.StartLighten());

        private void OnChooseAllClick(object sender, RoutedEventArgs e) => Contained(page => page.ChooseAll());

        private void OnChooseNoneClick(object sender, RoutedEventArgs e) => Contained(page => page.ChooseNone());

        private void OnEraseClick(object sender, RoutedEventArgs e) => Contained(page => page.Erase());

        private void Contained(Action<RackCadPerformancePageViewModel> interaction)
        {
            var page = Page;
            if (page == null) return;
            try
            {
                interaction(page);
            }
            catch (Exception ex)
            {
                page.ReportFailure(ex);
            }
        }
    }
}
