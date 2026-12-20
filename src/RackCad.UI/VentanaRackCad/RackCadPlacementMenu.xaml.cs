using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-80 (ID78): the view of the menu «Posición y tamaño». It only says which entry was clicked; the window runs it.</summary>
    public partial class RackCadPlacementMenu : UserControl
    {
        public RackCadPlacementMenu() => InitializeComponent();

        public event Action<RackCadPlacementMenuItem> ItemChosen;

        /// <summary>The keyboard goes to the first entry that can be used; the entries are made before, so they exist. False when there is none.</summary>
        public bool FocusFirst()
        {
            UpdateLayout();
            return MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: RackCadPlacementMenuItem item }) ItemChosen?.Invoke(item);
        }
    }
}
