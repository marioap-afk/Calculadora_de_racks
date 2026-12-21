using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Rendimiento» in the RackCad window (I-82): a page of the window behind «Rendimiento» of the header, like «Ayuda», so it is reached with
    /// the list folded and in a narrow window. Its buttons hand RACKRENDIMIENTO and RACKALIGERAR to AutoCAD through the door of the host; what
    /// the commands answer opens the page and is shown there.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private RackCadPerformancePageViewModel _performance;

        private IRackCadPerformancePort PerformanceDoor => _door as IRackCadPerformancePort;

        /// <summary>The page «Rendimiento».</summary>
        public RackCadPerformancePageViewModel Performance => _performance ??= new RackCadPerformancePageViewModel(
            PerformanceDoor == null ? null : () => PerformanceDoor.Analyze(),
            PerformanceDoor == null ? null : request => PerformanceDoor.Lighten(request),
            RefusalText,
            (text, failed) => Say(text, failed));

        public bool IsRendimientoPage => _page == RackCadWindowPage.Rendimiento;

        /// <summary>«Rendimiento» of the header.</summary>
        public void ShowPerformance() => ShowPage(RackCadWindowPage.Rendimiento);

        // Called once by the constructor.
        private void WirePerformance()
        {
            if (PerformanceDoor is { } door) door.PerformanceShown += OnPerformanceShown;
        }

        private void OnPerformanceShown(RackCadPerformanceShown shown)
            => Contained(() =>
            {
                Performance.Show(shown);
                ShowPage(RackCadWindowPage.Rendimiento);
            });
    }
}
