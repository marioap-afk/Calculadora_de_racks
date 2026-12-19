using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-80 (ID78): the view of the menu «Posición y tamaño». It only hands each click to its view-model.</summary>
    public partial class RackCadPlacementMenu : UserControl
    {
        public RackCadPlacementMenu() => InitializeComponent();

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is RackCadPlacementMenuViewModel menu && sender is FrameworkElement { DataContext: RackCadPlacementMenuItem item }) menu.Run(item);
        }
    }
}
