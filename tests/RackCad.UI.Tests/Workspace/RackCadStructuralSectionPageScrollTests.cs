#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-87 (provisional; evidencia I-64 VENTANA-RACKCAD, O-1): con la paleta baja la página «Perfil estructural» no cabe. La rueda sobre la
    /// vista previa desplaza la página (lo que hay bajo el puntero la pasa a la página, ancha o estrecha), y al terminar una inserción la
    /// respuesta de AutoCAD queda a la vista sin mover el foco; si ya se veía, la página no se mueve. Son pruebas del árbol WPF: no
    /// sustituyen la prueba en la paleta real de AutoCAD.
    /// </summary>
    public partial class RackCadStructuralSectionPageTests
    {
        private const double ShortHeight = 500;
        private const double TallHeight = 2400;

        private static StructuralSectionPageView OpenIn(Rig rig, RackCadWindowView view, double width, double height)
        {
            rig.OpenWithW12X26();
            LayIn(view, width, height);
            return (StructuralSectionPageView)view.StructuralSectionPage.Content;
        }

        private static void LayIn(FrameworkElement view, double width, double height)
        {
            view.Measure(new Size(width, height));
            view.Arrange(new Rect(0, 0, width, height));
            view.UpdateLayout();
        }

        // What the deferred work of the page (Loaded priority) does before the test looks.
        private static void RunPending()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        // The element the mouse is over at the middle of the visible part of the preview: the one WPF gives the wheel to.
        private static IInputElement UnderTheMouseOnThePreview(RackCadWindowView view, StructuralSectionPageView page)
        {
            var preview = page.Controls!.Preview;
            var scroll = page.SectionPageScroll;
            var box = preview.TransformToAncestor(scroll).TransformBounds(new Rect(preview.RenderSize));
            var visible = Rect.Intersect(box, new Rect(0, 0, scroll.ViewportWidth, scroll.ViewportHeight));
            Assert.False(visible.IsEmpty, "la vista previa no se ve");
            var point = scroll.TranslatePoint(new Point(visible.X + visible.Width / 2, visible.Y + visible.Height / 2), view);
            // VisualTreeHelper, not InputHitTest: the view is laid out without a window, so nothing of it counts as visible to input. Without
            // a window it would also hit the pages that are not shown: what is not Visible is skipped, as input does.
            DependencyObject? hit = null;
            VisualTreeHelper.HitTest(view,
                target => target is UIElement element && (element.Visibility != Visibility.Visible || !element.IsHitTestVisible)
                    ? HitTestFilterBehavior.ContinueSkipSelfAndChildren
                    : HitTestFilterBehavior.Continue,
                result =>
                {
                    hit = result.VisualHit;
                    return HitTestResultBehavior.Stop;
                },
                new PointHitTestParameters(point));
            while (hit != null && !(hit is UIElement)) hit = VisualTreeHelper.GetParent(hit);
            Assert.NotNull(hit);
            Assert.True(hit == preview || preview.IsAncestorOf(hit!), "bajo el puntero hay " + hit!.GetType().Name + " " + (hit as FrameworkElement)?.Name);
            return (IInputElement)hit;
        }

        private static void WheelDown(IInputElement over) =>
            over.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.MouseWheelEvent });

        private static void Answer(Rig rig, StructuralSectionPageView page)
        {
            page.SectionInsertButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            var request = Assert.Single(rig.Door.Inserts);
            rig.Door.Start(request.RequestId);
            rig.Door.Answered(StructuralSectionDoorRules.Inserted(request.RequestId, request.Section, "RACKCAD_SECCION_W12X26", "RackCad: W12X26 insertada", true));
        }

        private static bool IsInView(ScrollViewer scroll, FrameworkElement element)
        {
            var box = element.TransformToAncestor(scroll).TransformBounds(new Rect(element.RenderSize));
            return box.Top >= -0.5 && box.Bottom <= scroll.ViewportHeight + 0.5;
        }

        [Theory]
        [InlineData(1000.0)] // the preview beside the parameters
        [InlineData(600.0)]  // narrow: the preview below them
        public void TheWheelOverThePreviewScrollsAShortPage(double width)
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, width, ShortHeight);
                var scroll = page.SectionPageScroll;
                Assert.Equal(width < 1000, page.PreviewBelow);
                Assert.True(scroll.ScrollableHeight > 0, scroll.ScrollableHeight.ToString());
                if (page.PreviewBelow)
                {
                    scroll.ScrollToVerticalOffset(page.SectionPreviewPanel.TransformToAncestor(scroll).Transform(new Point()).Y - 20);
                    LayIn(view, width, ShortHeight);
                }

                var before = scroll.VerticalOffset;
                var over = UnderTheMouseOnThePreview(view, page);
                WheelDown(over);
                LayIn(view, width, ShortHeight);

                Assert.True(scroll.VerticalOffset > before, $"{before} -> {scroll.VerticalOffset}");
            });
        }

        [Fact]
        public void InATallWindowThereIsNothingToScrollAndTheWheelMovesNothing()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, 1000, TallHeight);
                var scroll = page.SectionPageScroll;
                Assert.Equal(0, scroll.ScrollableHeight);

                WheelDown(UnderTheMouseOnThePreview(view, page));
                LayIn(view, 1000, TallHeight);

                Assert.Equal(0, scroll.VerticalOffset);
            });
        }

        [Fact]
        public void InAShortWindowTheAnswerOfAutoCadComesIntoViewWithoutMovingTheFocus()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, 1000, ShortHeight);
                var scroll = page.SectionPageScroll;
                var focused = Keyboard.FocusedElement;

                Answer(rig, page);
                LayIn(view, 1000, ShortHeight);
                Assert.Equal(Visibility.Visible, page.SectionStatusPanel.Visibility);
                Assert.False(IsInView(scroll, page.SectionStatusPanel)); // below the fold until the page brings it
                RunPending();
                LayIn(view, 1000, ShortHeight);

                Assert.True(scroll.VerticalOffset > 0);
                Assert.True(IsInView(scroll, page.SectionStatusPanel), scroll.VerticalOffset.ToString());
                Assert.Same(focused, Keyboard.FocusedElement);
                Assert.StartsWith("AutoCAD insertó «W12X26»", page.SectionStatusText.Text);
            });
        }

        [Fact]
        public void AnAnswerAlreadyInViewDoesNotMoveThePage()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, 1000, TallHeight);

                Answer(rig, page);
                RunPending();
                LayIn(view, 1000, TallHeight);

                Assert.Equal(0, page.SectionPageScroll.VerticalOffset);
                Assert.True(IsInView(page.SectionPageScroll, page.SectionStatusPanel));
            });
        }

        [Fact]
        public void AWaitThatClearsTheAnswerDoesNotScroll()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, 1000, ShortHeight);

                page.SectionInsertButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                RunPending();
                LayIn(view, 1000, ShortHeight);

                Assert.Single(rig.Door.Inserts);
                Assert.Equal(Visibility.Collapsed, page.SectionStatusPanel.Visibility);
                Assert.Equal(0, page.SectionPageScroll.VerticalOffset);
            });
        }

        [Fact]
        public void AnAnswerThatArrivesWhileAnotherPageIsShownLeavesThePageAsItIs()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig();
                var view = new RackCadWindowView(rig.Window);
                var page = OpenIn(rig, view, 1000, ShortHeight);

                page.SectionInsertButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                var request = Assert.Single(rig.Door.Inserts);
                rig.Door.Start(request.RequestId);
                rig.Window.ShowPage(RackCadWindowPage.Nuevo);
                LayIn(view, 1000, ShortHeight);
                Assert.Equal(Visibility.Collapsed, view.StructuralSectionPage.Visibility);
                rig.Door.Answered(StructuralSectionDoorRules.Inserted(request.RequestId, request.Section, "RACKCAD_SECCION_W12X26", "RackCad: W12X26 insertada", true));
                RunPending();
                LayIn(view, 1000, ShortHeight);

                // Back on the page, it is where the user left it: a scroll asked while it was hidden would be applied by this layout.
                rig.Window.OpenStructuralSectionPage();
                LayIn(view, 1000, ShortHeight);
                RunPending();
                LayIn(view, 1000, ShortHeight);
                Assert.Equal(Visibility.Visible, view.StructuralSectionPage.Visibility);
                Assert.Equal(0, page.SectionPageScroll.VerticalOffset);
                Assert.False(rig.Window.ActionFailed, rig.Window.ActionMessage);
                Assert.StartsWith("AutoCAD insertó «W12X26»", page.SectionStatusText.Text);
            });
        }
    }
}
