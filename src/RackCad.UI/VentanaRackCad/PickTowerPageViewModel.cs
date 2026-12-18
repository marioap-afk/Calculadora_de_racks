using System;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): what the page «Torre de picking» needs of the window: whether there is a door and a drawing, whether another request
    /// waits, the request of the insertion (it answers a refusal, or null when the request waits), going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface IPickTowerPageHost
    {
        bool HasInsertDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        string RequestInsert(PickTowerRack rack, PickTowerViewSet views);

        /// <summary>Lote 5 (D-38): «Actualizar en el dibujo» of the tower opened; a refusal, or null when the request waits.</summary>
        string RequestTowerUpdate(SessionId session, string rackId, PickTowerRack rack);

        /// <summary>Lote 5: whether the drawing of a tower opened is the one the window presents (only there it is written).</summary>
        bool IsPresented(SessionId session);

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>Lote 5: what the one request of the page waits for: an insertion, the read of a tower of the drawing, or its update.</summary>
    internal enum PickTowerOperation
    {
        Insert,
        Read,
        Update,
    }

    /// <summary>
    /// I-79 (Lote 1; Lote 7, ADR-0076, front by front): «Nuevo › Torre de picking», the page of the window that describes a picking tower. This
    /// part is what it asks AutoCAD and what it answers: «Insertar en el dibujo…» hands the tower and the groups of views chosen to
    /// RACKTORREINSERTAR; since Lote 4 (ADR-0073) the views are saved as one tower, a rack of the drawing, that the page opens and writes in
    /// place (Lote 5). The other part, <c>PickTowerPageViewModel.Tower.cs</c>, is the tower itself. The page keeps nothing.
    /// </summary>
    public sealed partial class PickTowerPageViewModel : ObservableObject
    {
        public const string IntroText =
            "Describe la torre frente por frente: las cabeceras y el túnel son los mismos en todos; lo que lleva cada frente en cada nivel lo eliges "
            + "en la matriz. Se dibuja con los bloques que RackCad ya usa en Dinámico y Push Back. Las medidas van en pulgadas.";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar la torre.";

        public const string FixFirstText = "Corrige lo marcado en rojo para poder insertar la torre.";

        public const string OtherRequestText =
            "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a pulsar «Insertar en el dibujo…».";

        /// <summary>Lote 5: the tower has an error and the one opened cannot be written.</summary>
        public const string FixFirstUpdateText = "Corrige lo marcado en rojo para poder escribir la torre.";

        /// <summary>Lote 5 (D-37): the page has a tower typed and not inserted: a tower of the drawing does not open over it.</summary>
        public const string UnsavedNewText =
            "La página «Torre de picking» tiene una torre sin insertar: insértala o pulsa «Volver al ejemplo» antes de abrir una del dibujo.";

        private readonly IPickTowerPageHost _host;

        private long? _request;
        private PickTowerOperation _operation;
        private bool _taken;

        // Lote 5 (D-37): the tower of the drawing opened in the page, its drawing and its name; whether the page changed since it was loaded,
        // inserted or written, and a count of the changes (an update answered keeps the changes typed while it was written).
        private string _openedRackId;
        private SessionId? _openedSession;
        private string _openedName;
        private bool _dirty;
        private long _edits;
        private long _editsAtRequest;
        private PickTowerDesignRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;
        private string _report = string.Empty;
        private bool _unitsWarned;

        /// <summary>
        /// «Volver al ejemplo»: the generic tower the page starts with, and what the page had is discarded; a tower opened is let go (Lote 5).
        /// Not while a request waits (review of Lote 5): its answer is about the page as it was sent.
        /// </summary>
        public void ResetExample()
        {
            if (_request.HasValue) return;
            Load(PickTowerExample.Create());
            if (IsEditingTower) LetGo();
            RaiseInsert();
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…»

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        public bool HasInsertReason => InsertReason.Length > 0;

        private string InsertRefusal
        {
            get
            {
                if (!_host.HasInsertDoor) return NoDoorText;
                if (_request.HasValue) return WaitingText;
                if (!IsValid) return FixFirstText;
                if (IncludedViews == PickTowerViewSet.None) return PickTowerDoorRules.NoViewsText;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                if (!_host.HasDrawing) return NoDrawingText;
                return null;
            }
        }

        public bool IsWaiting => _request.HasValue;

        /// <summary>
        /// «Insertar en el dibujo…»: the tower and the groups of views chosen go to the door. With a tower of the drawing opened (Lote 5, D-40) it
        /// inserts ANOTHER tower: if the page keeps the name of the one opened, the new one gets the automatic name, so two towers never share it.
        /// </summary>
        public void Insert()
        {
            if (!CanInsert) return;
            var rack = Rack;
            if (IsEditingTower && string.Equals((rack.Name ?? string.Empty).Trim(), (_openedName ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                rack = rack with { Name = string.Empty };
            var refusal = _host.RequestInsert(rack, IncludedViews);
            if (refusal != null) SetStatus(refusal, failed: true, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // ------------------------------------------------------------------ Lote 5: a tower of the drawing opened in the page

        /// <summary>A tower of the drawing is opened in the page (D-37).</summary>
        public bool IsEditingTower => _openedRackId != null;

        /// <summary>The band of the page while a tower is opened.</summary>
        public string EditingText => IsEditingTower ? PickTowerEditRules.EditingText(_openedName) : string.Empty;

        /// <summary>The identity of the tower opened, or null.</summary>
        public string OpenedRackId => _openedRackId;

        /// <summary>The name of the tower opened, as the drawing has it, or null.</summary>
        public string OpenedName => _openedName;

        internal SessionId? OpenedSession => _openedSession;

        /// <summary>The page changed since it was loaded, inserted or written.</summary>
        public bool IsDirty => _dirty;

        /// <summary>
        /// Why a tower of the drawing does not open in the page now (D-37), or null: a request waits, or the page has changes not written (of the
        /// tower opened, or a tower not inserted). Opening the same tower again with no change only reads it again.
        /// </summary>
        internal string OpenRefusal()
        {
            if (_request.HasValue) return WaitingText;
            if (!_dirty) return null;
            return IsEditingTower ? PickTowerEditRules.UnwrittenText(_openedName) : UnsavedNewText;
        }

        public bool CanUpdate => IsEditingTower && UpdateRefusal == null;

        public string UpdateReason => IsEditingTower ? UpdateRefusal ?? string.Empty : string.Empty;

        public bool HasUpdateReason => UpdateReason.Length > 0;

        private string UpdateRefusal
        {
            get
            {
                if (!IsEditingTower) return null;
                if (!_host.HasInsertDoor) return NoDoorText;
                if (_request.HasValue) return WaitingText;
                if (!IsValid) return FixFirstUpdateText;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                if (!_openedSession.HasValue || !_host.IsPresented(_openedSession.Value)) return PickTowerEditRules.OtherDrawingOfText(_openedName);
                return null;
            }
        }

        /// <summary>«Actualizar en el dibujo» (D-38): the tower of the page goes to the door, for the tower opened.</summary>
        public void UpdateTower()
        {
            if (!CanUpdate) return;
            var refusal = _host.RequestTowerUpdate(_openedSession.Value, _openedRackId, Rack);
            if (refusal != null) SetStatus(refusal, failed: true, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        /// <summary>
        /// «Dejar de editarla»: the page lets the tower go and keeps what it shows, as a new tower; the drawing does not change. Its changes stay
        /// not written (review of Lote 5): another tower still does not open over them until they are inserted or «Volver al ejemplo».
        /// </summary>
        public void StopEditing()
        {
            if (!IsEditingTower || _request.HasValue) return;
            LetGo();
            SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        /// <summary>«Dejar de editarla» and «Volver al ejemplo» are off while a request waits (review of Lote 5).</summary>
        public bool CanLetGo => !_request.HasValue;

        /// <summary>The answer of the last read of a tower (for RACKEDITAR, which says what the read did); null while a read waits.</summary>
        internal PickTowerDesignRead LastRead => _lastRead;

        private void LetGo()
        {
            _openedRackId = null;
            _openedSession = null;
            _openedName = null;
            RaiseEditing();
        }

        /// <summary>What the page and the window say while the one request of the page waits.</summary>
        internal string WaitingText =>
            _operation == PickTowerOperation.Read ? PickTowerEditRules.ReadingText
            : _operation == PickTowerOperation.Update ? (_taken ? PickTowerEditRules.UpdateTakenText : PickTowerEditRules.UpdateWaitingText)
            : _taken ? PickTowerDoorRules.TakenText : PickTowerDoorRules.WaitingText;

        /// <summary>What the page says when its request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) =>
            _operation == PickTowerOperation.Read
                ? (drawingClosed ? "Se cerró el dibujo de la torre: no se abrió." : "Se dejó de esperar a AutoCAD: la torre no se abrió.")
            : _operation == PickTowerOperation.Update
                ? (drawingClosed ? "Se cerró el dibujo de la torre: no se escribió." : "Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. La página sigue con sus cambios.")
            : drawingClosed ? PickTowerDoorRules.DrawingClosedText : PickTowerDoorRules.StoppedText;

        /// <summary>The drawing of the tower opened was closed: the page lets it go and keeps what it shows, as a new tower.</summary>
        internal void OpenedDrawingClosed()
        {
            if (!IsEditingTower) return;
            LetGo();
            SetStatus("Se cerró el dibujo de la torre que estaba abierta: la página sigue con ella, como una torre nueva.", failed: false,
                report: string.Empty, unitsWarned: false);
            RaiseEditing();
            RaiseInsert();
        }

        public void GoHome() => _host.GoHome();

        /// <summary>Shown: the page keeps what was typed; it only says again whether «Insertar en el dibujo…» can go.</summary>
        public void Shown() => RaiseInsert();

        internal void HostChanged() => RaiseInsert();

        /// <summary>Runs a gesture of the view; a failure is said by the window and the page keeps working.</summary>
        public void Contained(Action interaction)
        {
            try
            {
                interaction?.Invoke();
            }
            catch (Exception ex)
            {
                _host.ShowError(ex);
            }
        }

        // ------------------------------------------------------------------ what the window tells the page

        internal void InsertWaiting(long requestId) => RequestWaiting(requestId, PickTowerOperation.Insert);

        /// <summary>Lote 5: the one request of the page waits (an insertion, a read or an update).</summary>
        internal void RequestWaiting(long requestId, PickTowerOperation operation)
        {
            _request = requestId;
            _operation = operation;
            _taken = false;
            _editsAtRequest = _edits; // review of Lote 5: what is typed while it waits is not what was sent
            if (operation == PickTowerOperation.Read) _lastRead = null;
            SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        internal void InsertTaken(long requestId)
        {
            if (_request != requestId) return;
            _taken = true;
            RaiseInsert();
        }

        internal void InsertAnswered(PickTowerInserted answer)
        {
            if (answer == null || _request != answer.RequestId || _operation != PickTowerOperation.Insert) return;
            _request = null;
            _taken = false;
            // Lote 5: a tower inserted is written; with a tower opened, what is not written is still its own change; and what was typed
            // while AutoCAD inserted is not written either (review of Lote 5).
            if (answer.Inserted && !IsEditingTower && _dirty && _edits == _editsAtRequest)
            {
                _dirty = false;
                OnPropertyChanged(nameof(IsDirty));
            }

            SetStatus(answer.Message ?? string.Empty, answer.Failed, answer.Report ?? string.Empty, answer.UnitsWarned);
            RaiseInsert();
        }

        /// <summary>Lote 5 (D-37): the read of a tower answered: it opens in the page with its name, or the page says why not.</summary>
        internal void ReadAnswered(PickTowerDesignRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || _operation != PickTowerOperation.Read) return;
            _request = null;
            _taken = false;
            _lastRead = read;
            if (read.Opens && read.Rack != null && _edits != _editsAtRequest)
            {
                // Review of Lote 5: the page changed while AutoCAD read: the tower is not loaded over those changes.
                _lastRead = PickTowerDesignRead.Refused(read.RequestId, read.RackId, read.Name, PickTowerEditRules.ChangedWhileReadingText);
                SetStatus(PickTowerEditRules.ChangedWhileReadingText, failed: true, report: string.Empty, unitsWarned: false);
            }
            else if (read.Opens && read.Rack != null)
            {
                _openedRackId = read.RackId;
                _openedSession = session;
                _openedName = read.Name;
                Load(read.Rack);
                SetStatus(string.Empty, failed: false, report: string.Empty, unitsWarned: false);
            }
            else
            {
                // Review of Lote 5: the tower opened is no longer a tower of the drawing: the page lets it go (what it shows stays, not written).
                if (IsEditingTower && string.Equals(read.RackId, _openedRackId, StringComparison.OrdinalIgnoreCase) && session == _openedSession
                    && (read.Reason == PickTowerEditRules.GoneText || read.Reason == PickTowerEditRules.NotATowerText))
                    LetGo();
                SetStatus(read.Reason ?? string.Empty, failed: true, report: string.Empty, unitsWarned: false);
            }

            RaiseEditing();
            RaiseInsert();
        }

        /// <summary>
        /// Lote 5 (D-38): the update answered. Written: the tower has the name it was written with, and the page is written unless it was
        /// changed while AutoCAD wrote it (that change stays to write). Not written: the page keeps its changes and says why.
        /// </summary>
        internal void UpdateAnswered(PickTowerUpdated answer)
        {
            if (answer == null || _request != answer.RequestId || _operation != PickTowerOperation.Update) return;
            _request = null;
            _taken = false;
            if (answer.Written)
            {
                if (!string.IsNullOrWhiteSpace(answer.RackName)) _openedName = answer.RackName.Trim();
                if (_edits == _editsAtRequest)
                {
                    if (!string.Equals(NameText, _openedName, StringComparison.Ordinal)) ShowName(_openedName);

                    _dirty = false;
                    OnPropertyChanged(nameof(IsDirty));
                }
            }

            SetStatus(answer.Message ?? string.Empty, failed: !answer.Written, report: string.Empty, unitsWarned: false);
            RaiseEditing();
            RaiseInsert();
        }

        internal void InsertStopped(string text)
        {
            _request = null;
            _taken = false;
            if (!string.IsNullOrEmpty(text)) SetStatus(text, failed: false, report: string.Empty, unitsWarned: false);
            RaiseInsert();
        }

        // ------------------------------------------------------------------ the answer, as the page shows it

        public string StatusText => _status;

        public bool HasStatus => _status.Length > 0;

        public bool StatusFailed => _statusFailed;

        public string ReportText => _report;

        public bool HasReport => _report.Length > 0;

        public string UnitsText => _unitsWarned ? PickTowerDoorRules.UnitsText : string.Empty;

        public bool HasUnitsNotice => _unitsWarned;

        private void SetStatus(string status, bool failed, string report, bool unitsWarned)
        {
            _status = (status ?? string.Empty).Trim();
            _statusFailed = failed && _status.Length > 0;
            _report = (report ?? string.Empty).Trim();
            _unitsWarned = unitsWarned;
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(HasStatus));
            OnPropertyChanged(nameof(StatusFailed));
            OnPropertyChanged(nameof(ReportText));
            OnPropertyChanged(nameof(HasReport));
            OnPropertyChanged(nameof(UnitsText));
            OnPropertyChanged(nameof(HasUnitsNotice));
        }

        private void RaiseInsert()
        {
            OnPropertyChanged(nameof(CanInsert));
            OnPropertyChanged(nameof(InsertReason));
            OnPropertyChanged(nameof(HasInsertReason));
            OnPropertyChanged(nameof(IsWaiting));
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateReason));
            OnPropertyChanged(nameof(HasUpdateReason));
            OnPropertyChanged(nameof(CanLetGo));
        }

        private void RaiseEditing()
        {
            OnPropertyChanged(nameof(IsEditingTower));
            OnPropertyChanged(nameof(EditingText));
            OnPropertyChanged(nameof(OpenedRackId));
            OnPropertyChanged(nameof(OpenedName));
            OnPropertyChanged(nameof(IsDirty));
        }
    }
}
