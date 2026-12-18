using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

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

        // The custom piece was chosen in the open list, which keeps the focus until it closes: its empty description takes it afterwards
        // (ADR-0069 §1). A choice made with the arrows or by typing on the closed list moves nothing: going through the pieces never ends in the box
        // (the independent review of I-77-L03).
        private void OnPieceListClosed(object sender, EventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not BomItemRowItem row || !row.TakeFocusAsked() || !row.IsCustom || !string.IsNullOrWhiteSpace(row.Description))
                return;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => Contained(() =>
            {
                var box = Of<TextBox>(this).FirstOrDefault(each => ReferenceEquals(each.DataContext, row)
                    && BindingOperations.GetBindingExpression(each, TextBox.TextProperty)?.ParentBinding.Path?.Path == nameof(BomItemRowItem.Description));
                if (box != null && box.IsVisible && box.IsEnabled) box.Focus();
            })));
        }

        private static IEnumerable<T> Of<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T found) yield return found;
                foreach (var deeper in Of<T>(child)) yield return deeper;
            }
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
