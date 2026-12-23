using System;
using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-88: «Editar aquí» of a column of the list, on the page of the rack. Its data context is the view-model of the window.</summary>
    public partial class RackCadSteelColumnOfferPanel : UserControl
    {
        public RackCadSteelColumnOfferPanel()
        {
            InitializeComponent();
        }

        private void OnEditSteelColumnHereClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not RackCadWindowViewModel window) return;
            try
            {
                window.EditSteelColumnHere();
            }
            catch (Exception ex)
            {
                window.ShowError(ex);
            }
        }
    }
}
