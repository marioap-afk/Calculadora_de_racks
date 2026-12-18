using System;
using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-79 Lote 5: «Editar aquí» of a picking tower of the list, on the page of the rack. Its data context is the view-model of the window.</summary>
    public partial class RackCadPickTowerOfferPanel : UserControl
    {
        public RackCadPickTowerOfferPanel()
        {
            InitializeComponent();
        }

        private void OnEditPickTowerHereClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not RackCadWindowViewModel window) return;
            try
            {
                window.EditPickTowerHere();
            }
            catch (Exception ex)
            {
                window.ShowError(ex);
            }
        }
    }
}
