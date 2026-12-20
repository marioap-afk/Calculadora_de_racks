using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-80: one entry of the menu «Posición y tamaño», as it reads now.</summary>
    public sealed class RackCadPlacementMenuItem
    {
        private readonly RackCadPlacementOption _option;

        internal RackCadPlacementMenuItem(RackCadPlacementOption option) => _option = option;

        public RackCadPlacementAction Action => _option.Action;

        public string MonitorId => _option.MonitorId;

        public string Label => _option.Label;

        public bool IsEnabled => _option.IsEnabled;

        /// <summary>The monitor the window is in.</summary>
        public bool IsCurrent => _option.IsCurrent;

        /// <summary>Why it cannot be used now; null when it can, so it has no tooltip.</summary>
        public string Reason => _option.IsEnabled ? null : _option.BlockedReason;

        public string AccessibleName => (Action == RackCadPlacementAction.MoveToMonitor ? "Mover a " : string.Empty) + Label + (IsCurrent ? ", monitor actual" : string.Empty);
    }

    /// <summary>I-80: the entries of one part of the menu, under their title.</summary>
    public sealed record RackCadPlacementMenuGroup(string Title, IReadOnlyList<RackCadPlacementMenuItem> Items);

    /// <summary>
    /// I-80 (ID78): the menu «Posición y tamaño» of the header. It asks the controller when it opens and when an entry is used, never in between:
    /// nothing follows the window nor the monitors. An action that does what was asked closes the menu; one that does not says why and stays.
    /// </summary>
    public sealed class RackCadPlacementMenuViewModel : ObservableObject
    {
        private readonly RackCadPlacementController _controller;
        private bool _isOpen;
        private string _where = string.Empty;
        private string _notice = string.Empty;
        private string _message = string.Empty;
        private IReadOnlyList<RackCadPlacementMenuGroup> _groups = Array.Empty<RackCadPlacementMenuGroup>();

        public RackCadPlacementMenuViewModel(RackCadPlacementController controller) => _controller = controller ?? throw new ArgumentNullException(nameof(controller));

        public bool IsOpen { get => _isOpen; private set => SetProperty(ref _isOpen, value); }

        /// <summary>Where the window is now.</summary>
        public string Where { get => _where; private set => SetProperty(ref _where, value); }

        /// <summary>What stops several entries at once (one monitor, the lock of AutoCAD); empty when nothing does.</summary>
        public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }

        /// <summary>Why the last action did not do what was asked; empty when it did.</summary>
        public string Message { get => _message; private set => SetProperty(ref _message, value); }

        public IReadOnlyList<RackCadPlacementMenuGroup> Groups { get => _groups; private set => SetProperty(ref _groups, value); }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
                return;
            }

            Message = string.Empty;
            Refresh();
            IsOpen = true;
        }

        public void Close() => IsOpen = false;

        public void Run(RackCadPlacementMenuItem item)
        {
            if (item == null) return;
            var message = Try(() =>
            {
                var result = _controller.Run(item.Action, item.MonitorId);
                return result.Done ? string.Empty : result.Message;
            });
            Message = message;
            if (message.Length == 0) Close();
            else Refresh();
        }

        private void Refresh()
        {
            var message = Try(() =>
            {
                var state = _controller.Describe();
                Where = state.Where;
                Notice = state.Notice;
                Groups = new[]
                {
                    Group("Mover a", state, RackCadPlacementAction.MoveToMonitor, RackCadPlacementAction.NextMonitor),
                    Group("Tamaño", state, RackCadPlacementAction.Maximize, RackCadPlacementAction.Restore, RackCadPlacementAction.LeftHalf, RackCadPlacementAction.RightHalf, RackCadPlacementAction.Center),
                    Group("AutoCAD", state, RackCadPlacementAction.DockLeft, RackCadPlacementAction.DockRight, RackCadPlacementAction.Undock),
                    Group("Si la ventana quedó mal", state, RackCadPlacementAction.Reset),
                }.Where(g => g.Items.Count > 0).ToList();
                return string.Empty;
            });
            if (message.Length == 0) return;
            Where = Notice = string.Empty;
            Groups = Array.Empty<RackCadPlacementMenuGroup>();
            if (Message.Length == 0) Message = message;
        }

        private static RackCadPlacementMenuGroup Group(string title, RackCadPlacementState state, params RackCadPlacementAction[] actions)
            => new(title, state.Options.Where(o => actions.Contains(o.Action)).Select(o => new RackCadPlacementMenuItem(o)).ToList());

        // A failure of AutoCAD is said in the menu; the host already wrote it in the log.
        private static string Try(Func<string> step)
        {
            try
            {
                return step();
            }
            catch (Exception ex)
            {
                return "AutoCAD no pudo hacerlo: " + (string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message);
            }
        }
    }
}
