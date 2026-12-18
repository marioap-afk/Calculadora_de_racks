using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// A linkable field of the Selectivo (I-74, Proposal V5 §4), shared by «Lo esencial» and the inspector of «Extremos y seguridad» (Lote 03,
    /// Proposal V3 §4.3). The events of its editor are subscribed once, and the item is followed while the control is loaded, so a new session
    /// of the item («Descartar», a confirmed write) is attached to the same control. A failure is contained and handed to the view.
    /// </summary>
    public partial class SelectiveLinkedFieldControl : UserControl
    {
        /// <summary>The field is a cell of a table: the row and the column name it, so it draws neither its label nor its unit (Lote 04).</summary>
        public static readonly DependencyProperty IsCompactProperty =
            DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(SelectiveLinkedFieldControl), new PropertyMetadata(false));

        /// <summary>
        /// The field is a cell of the table of a template (I-74 Lote 24, ADR-0070): only its box is drawn, and the line under the row says its source,
        /// its value in force, «Desvincular» and its error.
        /// </summary>
        public static readonly DependencyProperty IsBoxOnlyProperty =
            DependencyProperty.Register(nameof(IsBoxOnly), typeof(bool), typeof(SelectiveLinkedFieldControl),
                new PropertyMetadata(false, (control, args) => ((SelectiveLinkedFieldControl)control).Below.Visibility = (bool)args.NewValue ? Visibility.Collapsed : Visibility.Visible));

        /// <summary>The box shows a value another one gives (the row «Todos» of the table of a template, I-74 Lote 24): its text is gray.</summary>
        public static readonly DependencyProperty IsMutedProperty =
            DependencyProperty.Register(nameof(IsMuted), typeof(bool), typeof(SelectiveLinkedFieldControl),
                new PropertyMetadata(false, (control, args) => ((SelectiveLinkedFieldControl)control).ShowMuted((bool)args.NewValue)));

        private SelectiveLinkedFieldItem _followed;

        public SelectiveLinkedFieldControl()
        {
            InitializeComponent();
            Loaded += (_, _) => Contained(Wire);
            DataContextChanged += (_, _) => Contained(Wire);
            Unloaded += (_, _) => Contained(Unfollow);
            Editor.Committed += (_, _) => Contained(() => Item?.CommittedInTheControl());
            Editor.Refused += (_, reason) => Contained(() => Item?.RefusedInTheControl(reason));
            Editor.Box.TextChanged += (_, _) => Contained(() =>
            {
                if (IsAttached) Item.TextChangedInTheControl();
            });

            // I-74 (Proposal V5 §§4, 6.2, AR-I74-13): Escape. The control puts the committed text back in its own PreviewKeyDown (added
            // before this one, and it marks the key handled); with the committed text typed again no TextChanged follows, so the field
            // is told here that it was cancelled, and the pending and «Modificado» go away without asking the admission.
            Editor.Box.AddHandler(PreviewKeyDownEvent, new KeyEventHandler((_, args) => Contained(() =>
            {
                if (args.Key == Key.Escape && IsAttached) Item.CancelledInTheControl();
            })), handledEventsToo: true);

            // I-74 Lote 23 (ADR-0068): where the field was asked for, or comes back to the focus, with no variable yet, it starts with «=» and the
            // list of the variables drops; leaving with only that asks for nothing. The editor put its own handler first.
            Editor.Box.GotKeyboardFocus += (_, _) => Contained(() =>
            {
                if (!IsAttached || !Item.StartsWithEquals) return;
                Editor.Box.Text = "=";
                Editor.Box.CaretIndex = 1;
            });
            Editor.Box.LostKeyboardFocus += (_, args) => Contained(() =>
            {
                if (IsAttached && !Editor.OwnsFocus(args.NewFocus as DependencyObject)) Item.DropBareEquals();
            });
        }

        public bool IsCompact { get => (bool)GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }

        public bool IsBoxOnly { get => (bool)GetValue(IsBoxOnlyProperty); set => SetValue(IsBoxOnlyProperty, value); }

        public bool IsMuted { get => (bool)GetValue(IsMutedProperty); set => SetValue(IsMutedProperty, value); }

        private void ShowMuted(bool muted)
        {
            if (muted) Editor.Box.SetResourceReference(Control.ForegroundProperty, "ShellTextSecondaryBrush");
            else Editor.Box.ClearValue(Control.ForegroundProperty);
        }

        /// <summary>A failure of the control: the view that shows it says it in its own line of messages.</summary>
        public event EventHandler<Exception> Failed;

        private SelectiveLinkedFieldItem Item => DataContext as SelectiveLinkedFieldItem;

        private bool IsAttached => Item != null && ReferenceEquals(Editor.Session, Item.Session);

        private void Wire()
        {
            if (!ReferenceEquals(_followed, Item))
            {
                Unfollow();
                _followed = Item;
                if (_followed != null)
                {
                    _followed.PropertyChanged += OnItemChanged;
                    _followed.Opened += OnItemOpened;
                    if (_followed.TakeFocusAsked()) OnItemOpened(_followed, EventArgs.Empty); // «Variable…» of a list made this control just now
                }
            }

            if (Item == null) return;
            Editor.Label = Item.Label;
            if (!IsAttached) Editor.Attach(Item.Session);
        }

        private void Unfollow()
        {
            if (_followed != null)
            {
                _followed.PropertyChanged -= OnItemChanged;
                _followed.Opened -= OnItemOpened;
            }

            _followed = null;
        }

        // The item opened another session: the control takes it. The item committed a gesture of the view model: the control shows it.
        private void OnItemChanged(object sender, PropertyChangedEventArgs args) => Contained(() =>
        {
            var session = ((SelectiveLinkedFieldItem)sender).Session;
            if (args.PropertyName == nameof(SelectiveLinkedFieldItem.Session))
            {
                if (!ReferenceEquals(Editor.Session, session)) Editor.Attach(session);
            }
            else if (args.PropertyName == nameof(SelectiveLinkedFieldItem.Text) && ReferenceEquals(Editor.Session, session) && !session.IsDirty
                     && !string.Equals(Editor.Box.Text, session.Text, StringComparison.Ordinal))
            {
                Editor.ShowCommitted();
            }
            else if (args.PropertyName == nameof(SelectiveLinkedFieldItem.IsOpen) && ReferenceEquals(Editor.Session, session) && !((SelectiveLinkedFieldItem)sender).IsOpen)
            {
                Editor.ResetToCommitted(); // its list of variables goes with it
            }
        });

        // The field was asked for with a click or in its list, which keeps the focus until it ends: the box takes it afterwards.
        private void OnItemOpened(object sender, EventArgs args)
            => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => Contained(() =>
            {
                if (!ReferenceEquals(sender, _followed)) return;
                _followed.TakeFocusAsked();
                if (_followed.IsOpen && Editor.Box.IsVisible) Editor.Box.Focus();
            })));

        private void OnOpenClick(object sender, RoutedEventArgs e) => Contained(() => Item?.Open());

        private void OnCancelClick(object sender, RoutedEventArgs e) => Contained(() => Item?.Close());

        private void OnUnlinkClick(object sender, RoutedEventArgs e) => Contained(() => Item?.Unlink());

        private void Contained(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Failed?.Invoke(this, ex);
            }
        }
    }
}
