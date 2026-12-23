using System;
using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Application.ProjectVariables;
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

        /// <summary>
        /// The views of <paramref name="rack"/>: a new tower, or (Lote 8, D-72) the ones added to the tower <paramref name="rackId"/> of the drawing,
        /// which is written with them; <paramref name="onlyMissing"/> leaves out the ones it has there. Lote 9: with the items of its BOM and, for a new
        /// tower, its properties.
        /// </summary>
        string RequestInsert(PickTowerRack rack, PickTowerViewSet views, string rackId, bool onlyMissing, RackBomItemsWrite items, RackPropertiesWrite properties);

        /// <summary>
        /// Lote 16: the templates of frames and beams of the drawing the page offers, read again; a refusal, or null when the request waits. <paramref name="quiet"/>: nobody
        /// asked, the page only wants them, and a busy AutoCAD is no refusal to say.
        /// </summary>
        string RequestSteelTemplates(bool quiet);

        /// <summary>Lote 5 (D-38): «Actualizar» of the tower opened; a refusal, or null when the request waits.</summary>
        string RequestTowerUpdate(SessionId session, string rackId, PickTowerRack rack, RackBomItemsWrite items, RackPropertiesWrite properties);

        /// <summary>Lote 5: whether the drawing of a tower opened is the one the window presents (only there it is written).</summary>
        bool IsPresented(SessionId session);

        /// <summary>Lote 8: the drawing the window presents; null without one.</summary>
        SessionId? Presented { get; }

        /// <summary>Lote 8 («Volver a abrir»): the variables of that drawing, again; a refusal, or null when the request waits.</summary>
        string RequestVariables();

        /// <summary>Lote 8 («Cerrar el editor»): the page let its tower go; the window goes back to the rack of its list.</summary>
        void LeaveTower();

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
    /// part is its head, what it asks AutoCAD and what it answers. Lote 8 (D-71, ADR-0079): the head is the one of the editors of the other
    /// systems: the name, the state, «Actualizar» (RACKTORREAPLICAR), «Insertar en el dibujo…» or, for a tower of the drawing, «Insertar vista…»
    /// (RACKTORREINSERTAR, with the panel of the views), «Descartar», «Copiar como nueva» and «Cerrar el editor»; a tower just inserted stays opened.
    /// The other parts are the tower itself (<c>.Tower.cs</c>), its variables and template (<c>.Links.cs</c>) and, since Lote 9 (ADR-0081), its safety
    /// (<c>.Safety.cs</c>) and the tabs «Partidas del BOM» and «Propiedades» (<c>.Items.cs</c>). The page keeps nothing.
    /// </summary>
    public sealed partial class PickTowerPageViewModel : ObservableObject
    {
        public const string IntroText =
            "Describe la torre frente por frente: las cabeceras y el túnel son los mismos en todos; lo que lleva cada frente en cada nivel lo eliges "
            + "en la matriz. Las medidas se escriben en pulgadas (in), o con su unidad, como 3[m]; al lado se lee cuánto es en metros. En cualquier "
            + "número puedes escribir «=» y una variable del dibujo.";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar la torre.";

        public const string FixFirstText = "Corrige lo marcado en rojo para poder insertar la torre.";

        public const string OtherRequestText = "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a intentarlo.";

        /// <summary>Lote 8: «Actualizar» of a tower that is not in the drawing.</summary>
        public const string NotInsertedText = "La torre todavía no está en el dibujo: primero insértala con «Insertar en el dibujo…».";

        public const string NothingToUpdateText = "Sin cambios que escribir.";

        public const string DiscardedText = "Borrador descartado: la torre vuelve a como se leyó o se escribió por última vez.";

        public const string DiscardedNewText = "Borrador descartado: la página vuelve a la torre de ejemplo.";

        /// <summary>Lote 5: the tower has an error and the one opened cannot be written.</summary>
        public const string FixFirstUpdateText = "Corrige lo marcado en rojo para poder escribir la torre.";

        /// <summary>Lote 5 (D-37): the page has a tower typed and not inserted: a tower of the drawing does not open over it.</summary>
        public const string UnsavedNewText =
            "La página «Torre de picking» tiene una torre sin insertar: insértala o pulsa «Descartar» antes de abrir una del dibujo.";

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

        // Lote 8: what «Descartar» goes back to, what was sent with the request that waits, and the generic tower the page starts with.
        private PickTowerRack _base;
        private IReadOnlyDictionary<PropertyId, string> _baseVariables;
        private PickTowerRack _sent;
        private IReadOnlyDictionary<PropertyId, string> _sentVariables;
        private PickTowerRack _example;
        private bool _wasShown;
        private bool _insertOpen;
        private bool _onlyMissing = true;
        private bool _confirmingClose;
        private bool _statusIsOfAChange;

        /// <summary>Lote 8 (I-64, O-5): a command that is not of the window changed the drawing of the tower opened.</summary>
        public RackEditorDrawingChange DrawingChange { get; }

        // ------------------------------------------------------------------ «Descartar», «Copiar como nueva» and «Cerrar el editor»

        // Lote 9: with the safety of a new rack, which reads the catalogue: not before the page is seen, so the window opens without it.
        private void LoadExample()
        {
            _example = _wasShown ? PickTowerExample.Create(PreviewCatalog) : PickTowerExample.Create();
            SetBase(_example, null);
            Load(_example);
            NewTabs();
        }

        private void SetBase(PickTowerRack rack, IReadOnlyDictionary<PropertyId, string> variables)
        {
            _base = rack;
            _baseVariables = variables;
        }

        /// <summary>There is something to discard: changes not written or, in a tower that is not in the drawing, anything but the example. Not while a request waits.</summary>
        public bool CanDiscard => !_request.HasValue && (IsDirty || (!IsEditingTower && !ReferenceEquals(Draft, _example)));

        public string DiscardToolTip => IsEditingTower ? "Quita los cambios sin escribir: la torre vuelve a como se leyó o se escribió por última vez."
            : "Quita esta torre y vuelve a la de ejemplo.";

        /// <summary>«Descartar»: the tower opened as it was read or last written; a tower that is not in the drawing gives way to the example.</summary>
        public void Discard()
        {
            if (!CanDiscard) return;
            CloseQuestions();
            if (IsEditingTower)
            {
                Load(_base, _baseVariables);
                ResetTabs();
            }
            else
            {
                LoadExample();
            }

            SetStatus(IsEditingTower ? DiscardedText : DiscardedNewText, failed: false);
            _statusIsOfAChange = true; // the next change takes it away: the tower is no longer as it was read
        }

        /// <summary>
        /// «Copiar como nueva»: the page lets the tower go and keeps what it shows, as a new tower, with no name so that two never share it; the
        /// drawing does not change. Its changes stay not written (review of Lote 5): another tower does not open over them.
        /// </summary>
        public void StopEditing()
        {
            if (!CanCopy) return;
            var name = _openedName;
            CloseQuestions();
            LetGoAsNew();
            ShowName(string.Empty);
            SetStatus("Es una torre nueva, copia de «" + name + "»: todavía no está en el dibujo. Si no le pones nombre, toma el automático al insertarla.", failed: false);
        }

        public bool CanCopy => IsEditingTower && !_request.HasValue;

        /// <summary>«Cerrar el editor»: with changes it asks inline first.</summary>
        public void RequestClose()
        {
            if (!CanCopy) return;
            if (IsDirty) SetConfirmingClose(true);
            else CloseTower();
        }

        public bool IsConfirmingClose => _confirmingClose;

        public const string CloseQuestion = "La torre tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?";

        public void ConfirmClose()
        {
            if (_confirmingClose && CanCopy) CloseTower();
        }

        public void CancelClose() => SetConfirmingClose(false);

        private void SetConfirmingClose(bool value)
        {
            if (SetProperty(ref _confirmingClose, value, nameof(IsConfirmingClose)) && value) SetInsertOpen(false);
        }

        // The page starts again with the example, and the window goes back to the rack of its list.
        private void CloseTower()
        {
            Restart();
            _host.LeaveTower();
        }

        private void Restart()
        {
            CloseQuestions();
            LetGo();
            SelectedTab = MatrixTabIndex;
            LoadExample();
            SetStatus(string.Empty, failed: false);
        }

        /// <summary>«Nuevo › Torre de picking» and RACKTORRE: a new tower. The one of the drawing that is opened gives way, unless it has changes not written.</summary>
        internal void StartNew()
        {
            if (!IsEditingTower || _request.HasValue) return;
            if (IsDirty) SetStatus(PickTowerEditRules.UnwrittenText(_openedName), failed: true);
            else Restart();
        }

        private void CloseQuestions()
        {
            SetConfirmingClose(false);
            SetInsertOpen(false);
        }

        // ------------------------------------------------------------------ «Insertar en el dibujo…» and «Insertar vista…»

        /// <summary>The panel of the views is open, under the head.</summary>
        public bool IsInsertPanelOpen => _insertOpen;

        public bool CanOpenInsertPanel => _host.HasInsertDoor && !_request.HasValue;

        /// <summary>The panel opens also when nothing can be inserted now: it says why.</summary>
        public void OpenInsertPanel()
        {
            if (!CanOpenInsertPanel) return;
            SetConfirmingClose(false);
            SetInsertOpen(true);
        }

        public void CloseInsertPanel() => SetInsertOpen(false);

        private void SetInsertOpen(bool value) => SetProperty(ref _insertOpen, value, nameof(IsInsertPanelOpen));

        /// <summary>«Solo las que faltan en el dibujo», of a tower that is there.</summary>
        public bool OnlyMissing
        {
            get => _onlyMissing;
            set => SetProperty(ref _onlyMissing, value);
        }

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        public bool HasInsertReason => InsertReason.Length > 0;

        private string InsertRefusal
        {
            get
            {
                if (TowerRefusal is { } refusal) return refusal;
                if (!_host.HasDrawing) return NoDrawingText;
                if (IsEditingTower && DrawingChange.IsChanged) return DrawingChange.InsertBlockedText; // it would write the tower over the drawing
                if (IsNewTower && PropertiesRefusal is { } properties) return properties;
                return IncludedViews == PickTowerViewSet.None ? PickTowerDoorRules.NoViewsText : null;
            }
        }

        // Why the tower of the page can go nowhere now.
        private string TowerRefusal
        {
            get
            {
                if (!_host.HasInsertDoor) return NoDoorText;
                if (_request.HasValue) return WaitingText;
                if (_links.PendingText is { } pending) return pending;
                if (!IsValid) return IsEditingTower ? FixFirstUpdateText : FixFirstText;
                if (ItemsRefusal is { } items) return items;
                if (_host.OtherRequestWaiting) return OtherRequestText;
                return IsEditingTower && (!_openedSession.HasValue || !_host.IsPresented(_openedSession.Value)) ? PickTowerEditRules.OtherDrawingOfText(_openedName) : null;
            }
        }

        public bool IsWaiting => _request.HasValue;

        /// <summary>AutoCAD is writing the tower of the page.</summary>
        internal bool IsWriting => _request.HasValue && _operation != PickTowerOperation.Read;

        /// <summary>What the window has to say of the tower.</summary>
        internal void Say(string text, bool failed) => SetStatus(text, failed);

        /// <summary>
        /// «Insertar» of the panel: the tower and the groups of views chosen go to the door. With a tower of the drawing opened (Lote 8, D-72) they
        /// are added to it, and the ones it has are written with the tower of the page, as in the other editors.
        /// </summary>
        public void Insert()
        {
            if (!CanInsert) return;
            if (TakeNewestSteel() is { } refusal) // Lote 16: with the templates as the drawing has them now
            {
                SetStatus(refusal, failed: true);
                return;
            }

            Send(() => _host.RequestInsert(Draft, IncludedViews, _openedRackId, IsEditingTower && _onlyMissing, ItemsWrite(), IsNewTower ? PropertiesWrite() : null));
        }

        private void Send(Func<string> request)
        {
            if (request() is { } refusal) SetStatus(refusal, failed: true);
            RaiseHead();
        }

        // ------------------------------------------------------------------ Lote 5: a tower of the drawing opened in the page

        /// <summary>A tower of the drawing is opened in the page (D-37).</summary>
        public bool IsEditingTower => _openedRackId != null;

        public bool IsNewTower => !IsEditingTower;

        /// <summary>The line of the head while a tower is opened.</summary>
        public string EditingText => IsEditingTower ? PickTowerEditRules.EditingText(_openedName) : string.Empty;

        /// <summary>The identity of the tower opened, or null.</summary>
        public string OpenedRackId => _openedRackId;

        /// <summary>The name of the tower opened, as the drawing has it, or null.</summary>
        public string OpenedName => _openedName;

        internal SessionId? OpenedSession => _openedSession;

        /// <summary>The page changed since it was loaded, inserted or written, or a box has a text that is not confirmed.</summary>
        public bool IsDirty => _dirty || _links.Pending || TabsDirty;

        /// <summary>The state of the tower, in the words of the other editors.</summary>
        public string StateText => _request.HasValue ? (_operation == PickTowerOperation.Read ? "Leyendo" : "Escribiendo")
            : IsEditingTower ? (IsDirty ? "Modificado" : "Limpio")
            : IsDirty ? "Nueva · modificada" : "Nueva, sin insertar";

        /// <summary>What the page has: the tower of the drawing, or a new one.</summary>
        public string SubText => IsEditingTower ? EditingText
            : "Torre nueva, todavía sin insertar; si no le pones nombre, toma el automático al insertarla.";

        /// <summary>
        /// Why a tower of the drawing does not open in the page now (D-37), or null: a request waits, or the page has changes not written (of the
        /// tower opened, or a tower not inserted). Opening the same tower again with no change only reads it again.
        /// </summary>
        internal string OpenRefusal(bool reread = false)
        {
            if (_request.HasValue) return WaitingText;
            if (!IsDirty || reread) return null; // «Volver a leer del dibujo» says that it drops the changes
            return IsEditingTower ? PickTowerEditRules.UnwrittenText(_openedName) : UnsavedNewText;
        }

        public bool CanUpdate => UpdateRefusal == null;

        /// <summary>Why «Actualizar» is off.</summary>
        public string UpdateReason => UpdateRefusal ?? string.Empty;

        private string UpdateRefusal => TowerRefusal is { } refusal && (IsEditingTower || _request.HasValue) ? refusal
            : !IsEditingTower ? NotInsertedText
            : !IsDirty && !HasSteelChanged ? NothingToUpdateText : PropertiesRefusal; // Lote 16: a template the tower carries changed in the drawing

        public string UpdateToolTip => CanUpdate ? "Vuelve a dibujar en su lugar cada vista que la torre tiene en el dibujo; un «U» lo deshace." : UpdateReason;

        /// <summary>The line under the buttons: what stops the one that writes now, «Actualizar» of a tower of the drawing or «Insertar en el dibujo…» of a new one.</summary>
        public string HeadReason => IsEditingTower ? UpdateReason : TowerRefusal ?? (_host.HasDrawing ? string.Empty : NoDrawingText);

        /// <summary>«Actualizar» (D-38): the tower of the page goes to the door, for the tower opened; over a drawing that changed it asks first.</summary>
        public void UpdateTower()
        {
            if (!CanUpdate || DrawingChange.AsksBeforeWrite()) return;
            WriteTower();
        }

        private void WriteTower()
        {
            if (!CanUpdate) return;
            if (TakeNewestSteel() is { } refusal) // Lote 16: with the templates as the drawing has them now
            {
                SetStatus(refusal, failed: true);
                return;
            }

            if (CanUpdate) Send(() => _host.RequestTowerUpdate(_openedSession.Value, _openedRackId, Draft, ItemsWrite(), PropertiesWrite()));
        }

        /// <summary>The answer of the last read of a tower (for RACKEDITAR, which says what the read did); null while a read waits.</summary>
        internal PickTowerDesignRead LastRead => _lastRead;

        private void LetGo()
        {
            _openedRackId = null;
            _openedSession = null;
            _openedName = null;
            DrawingChange.Clear();
            RaiseHead();
        }

        /// <summary>The page stays with what it shows as a new tower: its items and its properties too, as rows of its own (review of Lote 9).</summary>
        private void LetGoAsNew()
        {
            LetGo();
            CopyTabs();
            RaiseHead();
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

        /// <summary>The template of the tower as the drawing has it: after a write, it is of the drawing.</summary>
        internal Domain.RackFrames.DrawingCabeceraTemplate WrittenTemplate => IsEditingTower ? _base.CabeceraTemplate : null;

        /// <summary>The drawing of the tower opened was closed: the page lets it go and keeps what it shows, as a new tower.</summary>
        internal void OpenedDrawingClosed()
        {
            if (!IsEditingTower) return;
            if (_operation != PickTowerOperation.Read) // one of «Actualizar todo» ends with the drawing; a read may be of another one (review of Lote 8)
            {
                _request = null;
                _taken = false;
            }

            CloseQuestions();
            LetGoAsNew();
            SetStatus("Se cerró el dibujo de la torre que estaba abierta: la página sigue con ella, como una torre nueva.", failed: false);
        }

        public void GoHome() => _host.GoHome();

        /// <summary>Shown: the page keeps what was typed; it only says again whether «Insertar en el dibujo…» can go.</summary>
        public void Shown()
        {
            if (!_wasShown)
            {
                _wasShown = true;
                if (!IsEditingTower && !IsDirty && ReferenceEquals(Draft, _example)) LoadExample();
            }

            RaiseHead();
        }

        internal void HostChanged() => RaiseHead();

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
            (_sent, _sentVariables) = (Draft, VariableNames());
            if (operation == PickTowerOperation.Read) _lastRead = null;
            SetConfirmingClose(false);
            SetStatus(string.Empty, failed: false);
            RaiseHead();
        }

        internal void InsertTaken(long requestId)
        {
            if (_request != requestId) return;
            _taken = true;
            RaiseHead();
        }

        /// <summary>The insertion answered. Inserted (Lote 8, D-71): the page stays with the tower, which is of the drawing now, and «Actualizar» writes it.</summary>
        internal void InsertAnswered(PickTowerInserted answer, SessionId session)
        {
            if (answer == null || _request != answer.RequestId || _operation != PickTowerOperation.Insert) return;
            _request = null;
            _taken = false;
            if (answer.Inserted && !string.IsNullOrWhiteSpace(answer.RackId))
            {
                // Both tabs are made while it is still new, if nobody looked at them: from here on they are the ones of a tower of the drawing.
                var (_, properties) = IsNewTower ? (ItemsTab, PropertiesTab) : default;
                _openedRackId = answer.RackId;
                _openedSession = session;
                SetInsertOpen(false);
                TakeAsWritten(answer.RackName);
                properties?.Answered(answer.AsWritten());
            }

            if (answer.StaleDraft) OfferReopen();
            SetStatus(answer.Message ?? string.Empty, answer.Failed, answer.Report ?? string.Empty, answer.UnitsWarned);
            RaiseHead();
        }

        // The drawing has what was sent, with the name it gave it; what was typed while AutoCAD wrote it is not there (review of Lote 5).
        private void TakeAsWritten(string name)
        {
            _openedName = string.IsNullOrWhiteSpace(name) ? _openedName ?? _sent.Name : name.Trim();
            SetBase(_sent with { Name = _openedName }, _sentVariables);
            _itemsTab?.Written(); // nobody wrote in the tabs while it waited (LockTabs)
            DrawingChange.Clear();
            if (_edits != _editsAtRequest) return;
            _dirty = false;
            if (!string.Equals(NameText, _openedName, StringComparison.Ordinal)) ShowName(_openedName);
        }

        /// <summary>
        /// Lote 5 (D-37): the read of a tower answered: it opens in the page with its name, or the page says why not. Lote 8 (I-74): it opens with
        /// the numbers its variables give now, over what the drawing has; a link that gives none is said and opens nothing.
        /// </summary>
        internal void ReadAnswered(PickTowerDesignRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || _operation != PickTowerOperation.Read) return;
            _request = null;
            _taken = false;
            _lastRead = read;
            if (read.Opens) _catalog = null; // the variants of now: a variable may give one just added to the catalog (review of Lote 10)
            var values = read.Opens && read.Rack != null ? PickTowerEffectiveDesign.Resolve(read.Rack, read.Variables, PreviewCatalog) : null;
            var refusal = values == null ? null
                : _edits != _editsAtRequest ? PickTowerEditRules.ChangedWhileReadingText // review of Lote 5: not over what was typed meanwhile
                : values.IsSuccess ? null : "No se pudo abrir la torre: " + values.Error + " Repáralo en «Variables».";
            if (refusal != null)
            {
                _lastRead = PickTowerDesignRead.Refused(read.RequestId, read.RackId, read.Name, refusal);
                SetStatus(refusal, failed: true);
            }
            else if (values != null)
            {
                if (!string.Equals(_openedRackId, read.RackId, StringComparison.OrdinalIgnoreCase)) SelectedTab = MatrixTabIndex; // as a new editor
                _openedRackId = read.RackId;
                _openedSession = session;
                _openedName = read.Name;
                _variables = read.Variables;
                _variablesOf = read.Variables == null ? null : session;
                CloseQuestions();
                DrawingChange.Clear();
                SetBase(read.Rack, values.Variables);
                Load(read.Rack, values.Variables);
                LoadTabs(read);
                SetStatus(string.Empty, failed: false);
                TakeValues(values);
            }
            else
            {
                // Review of Lote 5: the tower opened is no longer a tower of the drawing: the page lets it go (what it shows stays, not written).
                if (IsEditingTower && string.Equals(read.RackId, _openedRackId, StringComparison.OrdinalIgnoreCase) && session == _openedSession
                    && (read.Reason == PickTowerEditRules.GoneText || read.Reason == PickTowerEditRules.NotATowerText))
                    LetGoAsNew();
                SetStatus(read.Reason ?? string.Empty, failed: true);
            }

            RaiseHead();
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
                TakeAsWritten(answer.RackName);
                _propertiesTab?.Answered(answer.AsWritten());
            }

            SetStatus(answer.Message ?? string.Empty, failed: !answer.Written);
            RaiseHead();
        }

        internal void InsertStopped(string text, bool failed = false)
        {
            _request = null;
            _taken = false;
            if (!string.IsNullOrEmpty(text)) SetStatus(text, failed);
            RaiseHead();
        }

        // ------------------------------------------------------------------ the answer, as the page shows it

        public string StatusText => _status;

        public bool HasStatus => _status.Length > 0;

        public bool StatusFailed => _statusFailed;

        public string ReportText => _report;

        public bool HasReport => _report.Length > 0;

        public string UnitsText => _unitsWarned ? PickTowerDoorRules.UnitsText : string.Empty;

        public bool HasUnitsNotice => _unitsWarned;

        private void SetStatus(string status, bool failed, string report = "", bool unitsWarned = false)
        {
            _statusIsOfAChange = false;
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

        // The head of the page: what the tower is, its state and what each button can do.
        private void RaiseHead()
        {
            LockTabs();
            foreach (var name in HeadProperties) OnPropertyChanged(name);
            DrawingChange.Refresh();
        }

        private static readonly string[] HeadProperties =
        {
            nameof(IsEditingTower), nameof(IsNewTower), nameof(EditingText), nameof(OpenedRackId), nameof(OpenedName), nameof(IsDirty), nameof(StateText), nameof(SubText),
            nameof(CanUpdate), nameof(UpdateReason), nameof(UpdateToolTip), nameof(HeadReason), nameof(CanOpenInsertPanel), nameof(CanInsert), nameof(InsertReason),
            nameof(HasInsertReason), nameof(IsWaiting), nameof(CanDiscard), nameof(DiscardToolTip), nameof(CanCopy), nameof(OffersReopen),
        };
    }
}
