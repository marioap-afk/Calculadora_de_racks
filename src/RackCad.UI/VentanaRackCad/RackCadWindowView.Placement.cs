using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-80 (ID78): the button «Posición y tamaño» of the header and its menu. The menu opens over the page and under the header, so the page and
    /// its editor are neither rebuilt nor laid out again. It closes with its button, with Esc while the keyboard is in it, with a click on the rest
    /// of the window and when an action is done.
    /// </summary>
    public partial class RackCadWindowView
    {
        private RackCadPlacementMenuViewModel _placement;

        /// <summary>Gives the window its placement; without it (no palette) the button is not shown.</summary>
        public void UsePlacement(RackCadPlacementController controller)
        {
            if (_placement != null) throw new InvalidOperationException("The window already has its placement.");
            _placement = new RackCadPlacementMenuViewModel(controller);
            _placement.PropertyChanged += OnPlacementChanged;
            PlacementMenu.DataContext = _placement;
            PlacementMenu.ItemChosen += OnPlacementItemChosen;
            PlacementButton.Visibility = Visibility.Visible;
            PreviewMouseDown += OnWindowMouseDown;
        }

        private void OnPlacementClick(object sender, RoutedEventArgs e) => Contained(() => _placement.Toggle());

        // An action that is not done leaves the menu open with its entries made again: the one that had the keyboard is gone.
        private void OnPlacementItemChosen(RackCadPlacementMenuItem item) => Contained(() =>
        {
            _placement.Run(item);
            if (_placement.IsOpen) FocusPlacement();
        });

        // Without an entry to use (AutoCAD gave no reading), the button keeps the keyboard, so Esc still closes the menu.
        private void FocusPlacement()
        {
            if (!PlacementMenu.FocusFirst()) PlacementButton.Focus();
        }

        private void OnPlacementChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(RackCadPlacementMenuViewModel.IsOpen)) return;
            if (_placement.IsOpen)
            {
                PlacementMenu.Visibility = Visibility.Visible;
                FocusPlacement();
                return;
            }

            var hadKeyboard = PlacementMenu.IsKeyboardFocusWithin;
            PlacementMenu.Visibility = Visibility.Collapsed;
            if (hadKeyboard) PlacementButton.Focus();
        }

        private void OnPlacementKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || _placement is not { IsOpen: true }) return;
            e.Handled = true;
            Contained(_placement.Close);
        }

        // A click on the rest of the window closes the menu and still does what it does: it is not handled here.
        private void OnWindowMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_placement.IsOpen || IsInside(PlacementMenu, e.OriginalSource) || IsInside(PlacementButton, e.OriginalSource)) return;
            Contained(_placement.Close);
        }

        private static bool IsInside(Visual part, object source)
            => source is Visual visual && (ReferenceEquals(visual, part) || part.IsAncestorOf(visual));
    }
}
