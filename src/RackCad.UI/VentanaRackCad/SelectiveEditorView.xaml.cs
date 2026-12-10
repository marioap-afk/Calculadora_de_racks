using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RackCad.UI.Controls;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The view of the Selectivo editor of the RackCad window (I-64 A-14, line D, Selectivo E1-B). Like the view of the Dinámico editor it
    /// only passes the gestures of the user to the view-model: a field is committed with Enter or when it loses the focus, a click on the
    /// matrix selects with the modifiers of the keyboard, and «Cerrar el editor» with changes asks inline first. The lists of the view-model
    /// keep their items, so a commit never replaces the box that has the focus or the button under the mouse. Every failure is contained
    /// and said in the message of the editor.
    /// </summary>
    public partial class SelectiveEditorView : UserControl
    {
        private readonly SelectiveEditorViewModel _viewModel;

        public SelectiveEditorView(SelectiveEditorViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            InitializeComponent();
            DataContext = viewModel;
            WireCabecera(); // T4 cb: the editor of cabeceras takes the place of this one while it is open
        }

        public SelectiveEditorViewModel ViewModel => _viewModel;

        /// <summary>Below this width of the Matriz tab the inspector does not fit beside the matrix and goes below it (as in Dinámico).</summary>
        internal const double InspectorBesideWidth = DynamicEditorView.InspectorBesideWidth;

        /// <summary>Whether the inspector is below the matrix (a narrow window).</summary>
        internal bool InspectorBelow { get; private set; }

        private void OnMatrixTabSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.WidthChanged) return;
            PlaceInspector(e.NewSize.Width < InspectorBesideWidth);
        }

        private void PlaceInspector(bool below)
        {
            if (InspectorBelow == below) return;
            InspectorBelow = below;
            if (below)
            {
                Grid.SetRow(InspectorPanel, 1);
                Grid.SetColumn(InspectorPanel, 0);
                Grid.SetColumnSpan(InspectorPanel, 2);
                InspectorPanel.Width = double.NaN;
                InspectorPanel.Margin = new Thickness(0, 10, 0, 0);
                InspectorRow.Height = new GridLength(1, GridUnitType.Star);
            }
            else
            {
                Grid.SetRow(InspectorPanel, 0);
                Grid.SetColumn(InspectorPanel, 1);
                Grid.SetColumnSpan(InspectorPanel, 1);
                InspectorPanel.Width = 420;
                InspectorPanel.Margin = new Thickness(10, 0, 0, 0);
                InspectorRow.Height = new GridLength(0);
            }
        }

        private void OnFieldKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            Commit(sender);
        }

        private void OnFieldLostFocus(object sender, RoutedEventArgs e) => Commit(sender);

        private void Commit(object sender) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is DynamicFieldItem field) field.Commit();
        });

        // ------------------------------------------------------------------ I-74: «Peralte del poste», linkable (Proposal V5 §4)

        // The control of each linkable field and the item it is wired to: its events are subscribed once, and the item is followed while
        // the control is loaded, so a new session of the item («Descartar», a confirmed write) is attached to the same control.
        private readonly ConditionalWeakTable<LinkedPropertyEditor, LinkedFieldWiring> _linkedFields = new ConditionalWeakTable<LinkedPropertyEditor, LinkedFieldWiring>();

        private sealed class LinkedFieldWiring
        {
            public SelectiveLinkedFieldItem Item;
            public PropertyChangedEventHandler Follow;
        }

        private void OnLinkedFieldLoaded(object sender, RoutedEventArgs e) => Contained(() => WireLinkedField(sender as LinkedPropertyEditor));

        private void OnLinkedFieldDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
            => Contained(() => WireLinkedField(sender as LinkedPropertyEditor));

        private void OnLinkedFieldUnloaded(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if (sender is LinkedPropertyEditor editor && _linkedFields.TryGetValue(editor, out var wiring)) Unfollow(wiring);
        });

        private void WireLinkedField(LinkedPropertyEditor editor)
        {
            if (editor == null) return;
            if (!_linkedFields.TryGetValue(editor, out var wiring))
            {
                wiring = new LinkedFieldWiring();
                _linkedFields.Add(editor, wiring);
                editor.Committed += (_, _) => Contained(() => ItemOf(editor)?.CommittedInTheControl());
                editor.Refused += (_, reason) => Contained(() => ItemOf(editor)?.RefusedInTheControl(reason));
                editor.Box.TextChanged += (_, _) => Contained(() =>
                {
                    var item = ItemOf(editor);
                    if (item != null && ReferenceEquals(editor.Session, item.Session)) item.TextChangedInTheControl();
                });

                // I-74 (Proposal V5 §§4, 6.2, AR-I74-13): Escape. The control puts the committed text back in its own PreviewKeyDown (added
                // before this one, and it marks the key handled); with the committed text typed again no TextChanged follows, so the field
                // is told here that it was cancelled, and the pending and «Modificado» go away without asking the admission.
                editor.Box.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((_, args) => Contained(() =>
                {
                    if (args.Key != Key.Escape) return;
                    var item = ItemOf(editor);
                    if (item != null && ReferenceEquals(editor.Session, item.Session)) item.CancelledInTheControl();
                })), handledEventsToo: true);
            }

            var current = editor.DataContext as SelectiveLinkedFieldItem;
            if (!ReferenceEquals(wiring.Item, current) || wiring.Follow == null)
            {
                Unfollow(wiring);
                if (current == null) return;
                wiring.Item = current;
                wiring.Follow = (_, args) => Contained(() => Follow(editor, current, args.PropertyName));
                current.PropertyChanged += wiring.Follow;
            }

            editor.Label = current.Label;
            if (!ReferenceEquals(editor.Session, current.Session)) editor.Attach(current.Session);
        }

        // The item opened another session: the control takes it. The item committed a gesture of the view model: the control shows it.
        private static void Follow(LinkedPropertyEditor editor, SelectiveLinkedFieldItem item, string property)
        {
            if (property == nameof(SelectiveLinkedFieldItem.Session))
            {
                if (!ReferenceEquals(editor.Session, item.Session)) editor.Attach(item.Session);
                return;
            }

            if (property == nameof(SelectiveLinkedFieldItem.Text) && ReferenceEquals(editor.Session, item.Session) && !item.Session.IsDirty
                && !string.Equals(editor.Box.Text, item.Session.Text, StringComparison.Ordinal))
            {
                editor.ShowCommitted();
            }
        }

        private static void Unfollow(LinkedFieldWiring wiring)
        {
            if (wiring.Item != null && wiring.Follow != null) wiring.Item.PropertyChanged -= wiring.Follow;
            wiring.Item = null;
            wiring.Follow = null;
        }

        private static SelectiveLinkedFieldItem ItemOf(LinkedPropertyEditor editor) => editor.DataContext as SelectiveLinkedFieldItem;

        private void OnUnlinkClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveLinkedFieldItem item) item.Unlink();
        });

        private void OnCellClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is not SelectiveCellItem cell) return;
            var modifiers = Keyboard.Modifiers;
            _viewModel.ClickCell(cell.FrontIndex, cell.LevelIndex, modifiers.HasFlag(ModifierKeys.Control), modifiers.HasFlag(ModifierKeys.Shift));
        });

        private void OnColumnClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveColumnHead column) _viewModel.SelectFront(column.FrontIndex);
        });

        private void OnRowClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveMatrixRow row) _viewModel.SelectLevel(row.LevelIndex);
        });

        private void OnSelectAllClick(object sender, RoutedEventArgs e) => Contained(() => _viewModel.SelectAll());

        // A button of «Todos los fondos · Fondo 1 · Fondo n» over the matrix (the approved draft; no drop-down list, O-D of the smoke).
        private void OnFondoViewClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSegmentOption option) _viewModel.FondoScopeIndex = option.Value;
        });

        // A button of «Celda · Frente · Nivel · Todo» of the inspector (the approved draft).
        private void OnScopeClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSegmentOption option) _viewModel.SetScope((SelectiveEditScope)option.Value);
        });

        private void OnStartSegmentsClick(object sender, RoutedEventArgs e) => Contained(_viewModel.StartSegments);

        private void OnAddSegmentClick(object sender, RoutedEventArgs e) => Contained(_viewModel.AddSegment);

        private void OnApplySegmentsClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ApplySegments);

        private void OnClearSegmentsClick(object sender, RoutedEventArgs e) => Contained(_viewModel.ClearSegments);

        private void OnDiscardSegmentsClick(object sender, RoutedEventArgs e) => Contained(_viewModel.DiscardSegments);

        private void OnRemoveSegmentClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSegmentRow row) _viewModel.RemoveSegment(row.Index);
        });

        // I-72 A-12: «Se calcula» of a tramo. The rows are replaced by the gesture, so the mark is read again from them. The row that is
        // already the calculated one raises this when it is drawn: the view model does nothing then.
        private void OnCalculatedSegmentChecked(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSegmentRow row) _viewModel.SetCalculatedSegment(row.Index);
        });

        // E2 seguridad: «En todas las celdas» / «En ninguna» of a card of «Extremos y seguridad». T4 seg: the head of a card shows its family
        // in «Variante y medidas», and «Editar seguridad…» is not offered any more (SG-01; the classic dialog stays in RACKEDITAR).
        private void OnFamilyPickClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSafetyFamilyCard card) _viewModel.PickSafetyFamily(card.Type);
        });

        private void OnFamilyAllClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSafetyFamilyCard card) _viewModel.SetFamilyEverywhere(card.Type, true);
        });

        private void OnFamilyNoneClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            if ((sender as FrameworkElement)?.DataContext is SelectiveSafetyFamilyCard card) _viewModel.SetFamilyEverywhere(card.Type, false);
        });

        private void OnUpdateClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            // The name is bound on leaving its box: a click on «Actualizar» right after typing it must not lose it.
            NameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            _viewModel.RequestWrite();
        });

        // E2 P3: as «Actualizar», the name just typed goes to the draft first (a new Selectivo is inserted with it).
        private void OnInsertViewClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            NameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            _viewModel.InsertView();
        });

        // T4 ins: «Insertar N vistas» of the panel writes; the name just typed goes to the draft before, as with «Actualizar».
        private void OnInsertPanelInserting(object sender, EventArgs e) => Contained(() => NameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource());

        private void OnDiscardClick(object sender, RoutedEventArgs e) => Contained(() => _viewModel.Discard());

        private void OnCloseEditorClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            NameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            _viewModel.RequestClose();
        });

        // E2 Restaurar: «Restaurar layout…» opens its panel and «Restaurar lo marcado» restores; what was being written goes to the draft first
        // (the frontier CommitPendingEditors of the classic editor), so a value refused stops it and the view-model names it.
        private void OnRestoreClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            CommitFocusedText();
            _viewModel.OpenRestore();
        });

        private void OnRestoreConfirmClick(object sender, RoutedEventArgs e) => Contained(() =>
        {
            CommitFocusedText();
            _viewModel.ConfirmRestore();
        });

        private void OnRestoreCancelClick(object sender, RoutedEventArgs e) => Contained(_viewModel.CancelRestore);

        private void CommitFocusedText()
        {
            NameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            if (Keyboard.FocusedElement is TextBox { DataContext: DynamicFieldItem field }) field.Commit();
        }

        private void OnCloseYesClick(object sender, RoutedEventArgs e) => Contained(() => _viewModel.ConfirmClose());

        private void OnCloseNoClick(object sender, RoutedEventArgs e) => Contained(() => _viewModel.CancelClose());

        private void Contained(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _viewModel.Say("El editor tuvo un fallo contenido: " + ex.Message, error: true);
            }
        }
    }
}
