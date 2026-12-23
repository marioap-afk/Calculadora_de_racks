using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using RackCad.Application.Renaming;
using RackCad.UI.Controls;
using RackCad.UI.Shell;

namespace RackCad.UI
{
    /// <summary>What the window of RACKRENOMBRAR asks of its command when it closes.</summary>
    public enum RackRenameAsked
    {
        /// <summary>Closed, or applied: the command ends.</summary>
        Nothing,

        /// <summary>«Seleccionar racks…»: pick again from nothing.</summary>
        Select,

        /// <summary>«Agregar…»: pick more.</summary>
        Add,

        /// <summary>«Localizar en el dibujo»: show <see cref="RackRenameWindow.LocatedRackId"/> in the drawing and open the table again as it was (H200).</summary>
        Locate,
    }

    /// <summary>
    /// The window of RACKRENOMBRAR (I-81 §2.1). It shows a <see cref="RackRenameBatch"/> and hands it the gestures of the user; it decides nothing and
    /// does not know the drawing. To pick, it closes and says what it wants: the command picks and opens it again on the same batch.
    /// <para>
    /// Archetype C (ADR-0029): the shared dialog chrome, the common action factory with its visible disabled reasons, CenterOwner and a deterministic
    /// initial focus. Enter applies nothing: it changes many racks, and it is the key with which a field is finished. Closing by any other way than
    /// «Aplicar» writes nothing.
    /// </para>
    /// <para>
    /// H200: the search, «Solo con errores» and «Siguiente error» only change what the table lets be seen; the batch is applied whole, in its order.
    /// To locate a blocked line it closes as it does to pick, and the command opens it again on the same batch, with that line selected.
    /// </para>
    /// </summary>
    public partial class RackRenameWindow : Window
    {
        private readonly RackRenameBatch batch;
        private readonly Func<RackRenamePlan, RackRenameOutcome> apply;
        private readonly Button upButton;
        private readonly Button downButton;
        private readonly Button excludeButton;
        private readonly Button includeButton;
        private readonly Button errorsButton;
        private readonly Button applyButton;
        private readonly Button nextErrorButton;
        private readonly Button locateButton;
        private readonly ListCollectionView rows;

        /// <param name="apply">Applies that plan to the drawing, all of it or nothing.</param>
        public RackRenameWindow(RackRenameBatch batch, Func<RackRenamePlan, RackRenameOutcome> apply)
        {
            this.batch = batch ?? throw new ArgumentNullException(nameof(batch));
            this.apply = apply ?? throw new ArgumentNullException(nameof(apply));

            InitializeComponent();
            DialogWindowChrome.Apply(this);

            var selectButton = AddAction(TableActionsPanel, "SelectButton", new EditorAction("Seleccionar racks…"), (_, _) => Ask(RackRenameAsked.Select));
            AddAction(TableActionsPanel, "AddButton", new EditorAction("Agregar…"), (_, _) => Ask(RackRenameAsked.Add));
            upButton = AddAction(TableActionsPanel, "UpButton", new EditorAction("Subir"), (_, _) => Move(-1));
            downButton = AddAction(TableActionsPanel, "DownButton", new EditorAction("Bajar"), (_, _) => Move(1));
            excludeButton = AddAction(TableActionsPanel, "ExcludeButton", new EditorAction("Quitar"), (_, _) => batch.Include(SelectedRackIds(), isIncluded: false));
            includeButton = AddAction(TableActionsPanel, "IncludeButton", new EditorAction("Devolver"), (_, _) => batch.Include(SelectedRackIds(), isIncluded: true));
            errorsButton = AddAction(TableActionsPanel, "ErrorsButton", new EditorAction("Quitar los que tienen error"), (_, _) => batch.RemoveWithErrors());
            nextErrorButton = AddAction(TableActionsPanel, "NextErrorButton", new EditorAction("Siguiente error"), (_, _) => NextError());
            locateButton = AddAction(TableActionsPanel, "LocateButton", new EditorAction("Localizar en el dibujo"), (_, _) => Locate());
            AddAction(CloseActionsPanel, "CancelButton", new EditorAction("Cancelar", isCancel: true), (_, _) => Close());
            applyButton = AddAction(CloseActionsPanel, "ApplyButton", new EditorAction("Aplicar", isPrimary: true), Apply_Click);

            // A view of its own over the lines of the batch: the filters hide, they never take a line out of the batch nor move it. It looks again at a
            // line whenever its row changes, without starting the table again, so the table keeps its selection and its scroll.
            rows = new ListCollectionView(batch.Items) { Filter = item => batch.Shows((RackRenameItem)item), IsLiveFiltering = true };
            rows.LiveFilteringProperties.Add(nameof(RackRenameItem.Row));
            RacksGrid.ItemsSource = rows;

            DataContext = batch;
            batch.PropertyChanged += Batch_PropertyChanged;
            Closed += (_, _) =>
            {
                batch.PropertyChanged -= Batch_PropertyChanged; // the batch outlives this window
                rows.DetachFromSourceCollection();
            };
            PreviewKeyDown += Window_PreviewKeyDown;
            var located = Reselect(batch.TakeLocated());
            Present();
            FocusManager.SetFocusedElement(this, batch.Items.Count == 0 ? selectButton : located && locateButton.IsEnabled ? locateButton : PrefixBox);
        }

        public RackRenameAsked Asked { get; private set; }

        /// <summary>The rack «Localizar en el dibujo» asks to show; null when it was not pressed.</summary>
        public string LocatedRackId { get; private set; }

        private void Batch_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(RackRenameBatch.ShowOnlyBlocked) || e.PropertyName == nameof(RackRenameBatch.SearchText)) Refilter();
            Present();
        }

        // A filter changed: the table keeps selected the lines that are still seen. A line left in edition (F2 on «Incluir») is finished first,
        // because a view cannot be filtered again while one of its lines is being edited.
        private void Refilter()
        {
            RacksGrid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
            if (rows.IsAddingNew) rows.CancelNew();
            if (rows.IsEditingItem) rows.CommitEdit();
            rows.Refresh();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F8 && Keyboard.Modifiers == ModifierKeys.None)
            {
                if (nextErrorButton.IsEnabled) NextError();
                e.Handled = true;
            }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
        }

        private void RacksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => PresentActions();

        private void Present()
        {
            ErrorsPresenter.Message = batch.ErrorsText.Length == 0 ? EditorStatusMessage.None : EditorStatusMessage.Error(batch.ErrorsText);
            NoticesPresenter.Message = batch.NoticesText.Length == 0 ? EditorStatusMessage.None : EditorStatusMessage.Warning(batch.NoticesText);
            StatusPresenter.Message = batch.Status;
            PresentActions();
        }

        private void PresentActions()
        {
            if (applyButton == null) return; // the grid says its selection changed while the window is being made
            var noRow = RacksGrid.SelectedItems.Count == 0 ? "Elige antes una o varias filas de la tabla." : null;
            var moving = noRow ?? (batch.IsFiltered ? "Quita la búsqueda y «Solo con errores» para cambiar el orden: hay filas que no se ven." : null);
            Declare(upButton, moving);
            Declare(downButton, moving);
            Declare(excludeButton, noRow);
            Declare(includeButton, noRow);
            Declare(errorsButton, batch.HasErrorRows ? null : "Ningún rack incluido tiene un error.");
            Declare(nextErrorButton, batch.NextBlockedReason, "Selecciona la siguiente fila bloqueada (F8).");
            Declare(locateButton, batch.LocateBlockedReason(SelectedItems()), "Cierra la tabla un momento y acerca el dibujo a la vista del rack. Pulsa Enter en AutoCAD para volver.");
            Declare(applyButton, batch.ApplyBlockedReason);
        }

        /// <param name="help">What it does, said when it can be pressed.</param>
        private static void Declare(Button button, string disabledReason, string help = null)
        {
            button.IsEnabled = disabledReason == null;
            button.ToolTip = disabledReason ?? help;
            AutomationProperties.SetHelpText(button, disabledReason ?? help ?? string.Empty);
        }

        private Button AddAction(Panel panel, string name, EditorAction action, RoutedEventHandler onClick)
        {
            var button = EditorActions.Button(action, onClick);
            button.Name = name;
            button.Margin = ReferenceEquals(panel, TableActionsPanel) ? new Thickness(0, 0, 8, 8) : new Thickness(8, 0, 0, 0);
            panel.Children.Add(button);
            RegisterName(name, button);
            return button;
        }

        private IReadOnlyList<RackRenameItem> SelectedItems() => RacksGrid.SelectedItems.Cast<RackRenameItem>().ToList();

        private IReadOnlyList<string> SelectedRackIds() => SelectedItems().Select(item => item.Row.RackId).ToList();

        // From the last selected line, in the order of the table.
        private void NextError()
        {
            var after = SelectedItems().OrderBy(item => batch.Items.IndexOf(item)).LastOrDefault();
            var next = batch.NextBlocked(after);
            if (next != null) Show(next);
        }

        private void Show(RackRenameItem item)
        {
            RacksGrid.SelectedItems.Clear();
            RacksGrid.SelectedItem = item;
            RacksGrid.CurrentCell = new DataGridCellInfo(item, RacksGrid.Columns[0]);
            RacksGrid.ScrollIntoView(item);
        }

        // The line located before this window opened, when the table still has it and it is seen.
        private bool Reselect(string rackId)
        {
            var item = rackId == null ? null : batch.Items.FirstOrDefault(one => string.Equals(one.Row.RackId, rackId, StringComparison.OrdinalIgnoreCase));
            if (item == null || !batch.Shows(item)) return false;
            Show(item);
            return true;
        }

        private void Locate()
        {
            var selected = SelectedItems();
            if (batch.LocateBlockedReason(selected) != null) return;
            LocatedRackId = selected[0].Row.RackId;
            Ask(RackRenameAsked.Locate);
        }

        private void Move(int step)
        {
            batch.Move(SelectedRackIds(), step);
            if (RacksGrid.SelectedItem != null) RacksGrid.ScrollIntoView(RacksGrid.SelectedItem);
        }

        private void Ask(RackRenameAsked asked)
        {
            Asked = asked;
            Close();
        }

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            if (batch.Apply(apply)) Close();
        }
    }
}
