using System;
using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-78 (Lote 5): «Editar aquí» of a mezzanine of the list, on the page of the rack. Its data context is the view-model of the window.</summary>
    public partial class RackCadMezzanineOfferPanel : UserControl
    {
        public RackCadMezzanineOfferPanel()
        {
            InitializeComponent();
        }

        private void OnEditMezzanineHereClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not RackCadWindowViewModel window) return;
            try
            {
                window.EditMezzanineHere();
            }
            catch (Exception ex)
            {
                window.ShowError(ex);
            }
        }
    }
}
