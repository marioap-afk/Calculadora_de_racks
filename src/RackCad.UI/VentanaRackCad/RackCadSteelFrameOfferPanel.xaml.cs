using System;
using System.Windows;
using System.Windows.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-88: «Editar aquí» of a frame of the list, on the page of the rack. Its data context is the view-model of the window.</summary>
    public partial class RackCadSteelFrameOfferPanel : UserControl
    {
        public RackCadSteelFrameOfferPanel()
        {
            InitializeComponent();
        }

        private void OnEditSteelFrameHereClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not RackCadWindowViewModel window) return;
            try
            {
                window.EditSteelFrameHere();
            }
            catch (Exception ex)
            {
                window.ShowError(ex);
            }
        }
    }
}
