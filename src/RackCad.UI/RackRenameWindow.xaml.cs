using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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
    }

    /// <summary>
    /// The window of RACKRENOMBRAR (I-81 §2.1). It shows a <see cref="RackRenameBatch"/> and hands it the gestures of the user; it decides nothing and
    /// does not know the drawing. To pick, it closes and says what it wants: the command picks and opens it again on the same batch.
    /// <para>
    /// Archetype C (ADR-0029): the shared dialog chrome, the common action factory with its visible disabled reasons, CenterOwner and a deterministic
    /// initial focus. Enter applies nothing: it changes many racks, and it is the key with which a field is finished. Closing by any other way than
    /// «Aplicar» writes nothing.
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
            AddAction(CloseActionsPanel, "CancelButton", new EditorAction("Cancelar", isCancel: true), (_, _) => Close());
            applyButton = AddAction(CloseActionsPanel, "ApplyButton", new EditorAction("Aplicar", isPrimary: true), Apply_Click);

            DataContext = batch;
            batch.PropertyChanged += Batch_PropertyChanged;
            Closed += (_, _) => batch.PropertyChanged -= Batch_PropertyChanged; // the batch outlives this window
            Present();
            FocusManager.SetFocusedElement(this, batch.Items.Count == 0 ? selectButton : PrefixBox);
        }

        public RackRenameAsked Asked { get; private set; }

        private void Batch_PropertyChanged(object sender, PropertyChangedEventArgs e) => Present();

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
            Declare(upButton, noRow);
            Declare(downButton, noRow);
            Declare(excludeButton, noRow);
            Declare(includeButton, noRow);
            Declare(errorsButton, batch.HasErrorRows ? null : "Ningún rack incluido tiene un error.");
            Declare(applyButton, batch.ApplyBlockedReason);
        }

        private static void Declare(Button button, string disabledReason)
        {
            button.IsEnabled = disabledReason == null;
            button.ToolTip = disabledReason;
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

        private IReadOnlyList<string> SelectedRackIds() => RacksGrid.SelectedItems.Cast<RackRenameItem>().Select(item => item.Row.RackId).ToList();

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
