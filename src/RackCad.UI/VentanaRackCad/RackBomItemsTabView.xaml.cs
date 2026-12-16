using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The tab «Partidas del BOM» (I-77, ADR-0063): it only passes the gestures to its view-model.</summary>
    public partial class RackBomItemsTabView : UserControl
    {
        public RackBomItemsTabView()
        {
            InitializeComponent();
        }

        private RackBomItemsTabViewModel Tab => DataContext as RackBomItemsTabViewModel;

        private void OnAddClick(object sender, RoutedEventArgs e) => Contained(() => Tab?.AddItem());

        private void OnRemoveClick(object sender, RoutedEventArgs e)
            => Contained(() => Tab?.RemoveItem((sender as FrameworkElement)?.DataContext as BomItemRowItem));

        private void OnBoxLostFocus(object sender, RoutedEventArgs e) => Contained(() => Tab?.CommitItems());

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Contained(() => Tab?.CommitItems());
        }

        private static void Contained(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("RackBomItemsTabView: " + ex);
            }
        }
    }
}
