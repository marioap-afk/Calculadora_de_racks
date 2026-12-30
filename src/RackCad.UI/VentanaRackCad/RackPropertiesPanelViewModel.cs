using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95: the custom properties of ONE rack, read and written without its editor. It holds the table of the tab «Propiedades»
    /// (<see cref="RackPropertiesTabViewModel"/>) with its own buttons; the window asks AutoCAD (<c>RackCadWindowViewModel.RackProperties.cs</c>).
    /// </summary>
    public sealed class RackPropertiesPanelViewModel : ObservableObject
    {
        internal const string DrawingChangedText =
            "Una orden de AutoCAD cambió el dibujo desde que se leyeron estas propiedades. Si son otras, «Actualizar propiedades» no las escribirá.";

        private string _message = string.Empty;
        private bool _failed;
        private bool _writing;
        private bool _confirmingClose;
        private bool _drawingChanged;

        internal RackPropertiesPanelViewModel(SessionId session, string rackId, string name)
        {
            Session = session;
            RackId = rackId;
            Name = name;
            Tab.Changed += OnTabChanged;
        }

        internal SessionId Session { get; }

        public string RackId { get; }

        public string Name { get; }

        public string Title => "Propiedades de «" + Name + "»";

        public RackPropertiesTabViewModel Tab { get; } = new RackPropertiesTabViewModel();

        public bool IsDirty => Tab.IsDirty;

        public bool IsWriting => _writing;

        /// <summary>There is something to lose: a draft not written, or a write that waits for its answer.</summary>
        internal bool HasWork => IsDirty || _writing;

        public bool CanUpdate => IsDirty && !Tab.HasProblems && !_writing;

        public bool CanDiscard => IsDirty && !_writing;

        /// <summary>Only without changes: a read never replaces them.</summary>
        public bool CanReread => !HasWork;

        public bool CanClose => !_writing;

        public bool IsConfirmingClose => _confirmingClose;

        public string CloseLabel => _confirmingClose ? "Cerrar y perder los cambios" : "Cerrar";

        public string StatusText => Tab.HasProblems ? Tab.BlockedText : _message.Length > 0 ? _message : _drawingChanged ? DrawingChangedText : string.Empty;

        public bool StatusFailed => Tab.HasProblems || (_failed && _message.Length > 0);

        /// <summary>What AutoCAD read, in place of what there was.</summary>
        internal void Load(RackPropertiesRead read)
        {
            _drawingChanged = false;
            _message = string.Empty;
            Tab.Load(RackPropertiesDoorRules.Alone(read));
        }

        internal void Discard()
        {
            if (!CanDiscard) return;
            _message = string.Empty;
            Tab.Reset();
        }

        internal void Say(string text, bool failed)
        {
            _message = text ?? string.Empty;
            _failed = failed;
            RaiseAll();
        }

        internal void SetWriting(bool writing)
        {
            _writing = writing;
            if (writing) _confirmingClose = false;
            Tab.Lock(writing);
            RaiseAll();
        }

        /// <summary>Only a write AutoCAD did replaces the draft; any other answer leaves it as it is, to correct it or try again.</summary>
        internal void Answered(RackPropertiesDoorWritten answer)
        {
            SetWriting(false);
            if (answer.Written) Load(answer.Properties);
            Say(answer.Message, failed: !answer.Written);
        }

        internal void MarkDrawingChanged()
        {
            _drawingChanged = true;
            RaiseAll();
        }

        /// <summary>«Cerrar»: true when it can go; with changes it asks first.</summary>
        internal bool AskClose()
        {
            if (_writing) return false;
            if (!IsDirty || _confirmingClose) return true;
            _confirmingClose = true;
            RaiseAll();
            return false;
        }

        internal void CancelClose()
        {
            _confirmingClose = false;
            RaiseAll();
        }

        // The user goes on writing: the question of «Cerrar» and what the last write said are no longer about what is shown.
        private void OnTabChanged()
        {
            _confirmingClose = false;
            _message = string.Empty;
            RaiseAll();
        }

        private void RaiseAll()
        {
            foreach (var name in new[]
                     {
                         nameof(IsDirty), nameof(IsWriting), nameof(CanUpdate), nameof(CanDiscard), nameof(CanReread), nameof(CanClose),
                         nameof(IsConfirmingClose), nameof(CloseLabel), nameof(StatusText), nameof(StatusFailed),
                     })
                OnPropertyChanged(name);
        }
    }
}
