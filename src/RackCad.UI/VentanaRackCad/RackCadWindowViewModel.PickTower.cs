using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): «Nuevo › Torre de picking», the page of the window with a picking tower
    /// (<see cref="PickTowerPageViewModel"/>). The card «Torre de picking» of «Nuevo», RACKTORRE and «En la ventana» of the help open it. Its
    /// «Insertar en el dibujo…» is a request of the door like the others, with the rules of the page «Perfil estructural», its model: ONE in
    /// flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of
    /// a closed drawing; to RACKTORREINSERTAR. Without a door that implements <see cref="IRackCadPickTowerDoorPort"/>, the page describes and
    /// counts the tower and says it cannot write the drawing. Lote 5 (D-37, D-38): a tower of the list offers «Editar aquí» (RACKTORREABRIR, also
    /// inside RACKEDITAR), which opens it in the page, and the page writes it in place with «Actualizar» (RACKTORREAPLICAR); both
    /// are requests of the same door, with the same rules. Read: not a write, with its rack; update: a write with its rack; insertion: a write
    /// without one, also the one of «Insertar vista…» (Lote 8). Lote 8 (D-71, ADR-0079): the tower opened in the page is one more editor of the window:
    /// its state in the list, the veto of the close, «El dibujo cambió», «Actualizar todo», the variables and the templates of its drawing.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : IPickTowerPageHost
    {
        private IRackCadPickTowerDoorPort _towerDoor;

        // Lote 8: the read of the variables a tower that is not in the drawing asked for (0: none), and the drawing that could not give them, which is
        // not asked again until the page is shown again.
        private long _towerVariablesRequest;
        private SessionId? _towerWithoutVariables;

        // What the list of the racks last said of the tower opened.
        private (string RackId, bool IsDirty, bool IsWriting) _towerState;

        /// <summary>The page «Torre de picking».</summary>
        public PickTowerPageViewModel PickTower { get; private set; }

        /// <summary>«Nuevo › Torre de picking» is shown.</summary>
        public bool IsPickTowerPage => _page == RackCadWindowPage.TorrePicking;

        /// <summary>
        /// Shows the page «Torre de picking» (the card of «Nuevo», RACKTORRE) with a new tower: the one that was being described stays, and a tower of
        /// the drawing gives way unless it has changes (Lote 8). Contained, as every action of the window.
        /// </summary>
        public void OpenPickTowerPage()
        {
            Contained(() =>
            {
                PickTower.StartNew();
                if (IsPickTowerPage) PickTower.Shown();
                else ShowPage(RackCadWindowPage.TorrePicking);
            });
        }

        // Called once by the constructor: the page, the door, and what «Insertar en el dibujo…» follows.
        private void WirePickTower()
        {
            _towerDoor = _door as IRackCadPickTowerDoorPort;
            PickTower = new PickTowerPageViewModel(this, _catalog);
            if (_towerDoor != null)
            {
                _towerDoor.PickTowerInserted += OnPickTowerInserted;
                _towerDoor.PickTowerRead += OnPickTowerRead; // Lote 5
                _towerDoor.PickTowerUpdated += OnPickTowerUpdated; // Lote 5
                _door.RequestStarted += OnPickTowerRequestStarted;
            }

            PickTower.PropertyChanged += OnPickTowerChanged;
            PropertyChanged += OnWindowChangedForPickTower;
        }

        // The tower opened has changes, or not, or AutoCAD writes it: the list, the pages that redraw racks and «Actualizar todo» follow it.
        private void OnPickTowerChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PickTowerPageViewModel.IsEditingTower)) OnPropertyChanged(nameof(ShowBomOfTower));
            if (e.PropertyName == nameof(PickTowerPageViewModel.HasSteelChanged)) Contained(RaiseUpdateAll); // Lote 16: a changed template is something to write
            if (e.PropertyName != nameof(PickTowerPageViewModel.IsDirty) && e.PropertyName != nameof(PickTowerPageViewModel.IsWaiting)) return;
            var state = (PickTower.OpenedRackId, PickTower.IsDirty, PickTower.IsWriting);
            if (state == _towerState) return;
            var other = !string.Equals(state.OpenedRackId, _towerState.RackId, StringComparison.OrdinalIgnoreCase);
            _towerState = state;
            Contained(() =>
            {
                if (other) GiveTowerTemplates();
                RackList.RefreshStates();
                OnPropertyChanged(nameof(HeaderText));
                RefreshVariablesConflicts();
                RefreshTemplatesConflicts();
                RaiseUpdateAll();
            });
        }

        // Another request of the window waits, or not; the drawing presented changed: «Insertar en el dibujo…» follows.
        private void OnWindowChangedForPickTower(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => PickTower?.HostChanged());
        }

        // From ShowPage: what the center shows follows the page.
        private void PickTowerPageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsPickTowerPage));
            if (page != RackCadWindowPage.TorrePicking) return;
            _towerWithoutVariables = null;
            Contained(() =>
            {
                PickTower.Shown();
                if (!NeedTowerVariables() && TowerWantsData) NeedTemplates(Panel.PresentedSession.Value);
            });
        }

        // ------------------------------------------------------------------ Lote 8: the variables and the templates of the drawing

        // From Present: the window follows the drawing of AutoCAD. The templates of a new tower are asked there too, by PresentTemplates, which does not
        // ask again what could not be read.
        private void PresentPickTower()
        {
            OnPropertyChanged(nameof(ShowBomOfTower));
            GiveTowerTemplates();
            NeedTowerVariables();
        }

        // The page has a tower that is not in the drawing, so nothing read brought it the variables or the templates. Not while a command asks the window.
        private bool TowerWantsData
            => IsPickTowerPage && _towerDoor != null && !_shortcutAsking && _inFlight == null && Panel.PresentedSession.HasValue && !PickTower.IsEditingTower;

        // It asks for the variables without a word, and once per drawing when it cannot give them.
        private bool NeedTowerVariables()
        {
            if (!TowerWantsData || _variablesDoor == null || !PickTower.NeedsVariables || _towerWithoutVariables == Panel.PresentedSession) return false;
            AskTowerVariables(quiet: true);
            return true;
        }

        string IPickTowerPageHost.RequestVariables() => AskTowerVariables(quiet: false);

        // A refusal, or null when the request waits (or already answered, during the call). quiet: nobody asked for it; a door that is busy is asked again
        // when the window presents the drawing.
        private string AskTowerVariables(bool quiet)
        {
            if (_variablesDoor == null || !Panel.PresentedSession.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var session = Panel.PresentedSession.Value;
            var id = ++_lastRequestId;
            _towerVariablesRequest = id;
            _inFlight = new DoorRequest(id, false, session, null, null, null, IsVariables: true);
            RaiseWaiting();
            var result = AskForVariables(id, session);
            if (result.IsStarted) return null;
            if (_towerVariablesRequest == id) _towerVariablesRequest = 0;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            if (quiet && result.Status != RackCadClassicStatus.Busy) _towerWithoutVariables = session;
            RaiseWaiting();
            return RefusalText(result);
        }

        private bool IsTowerVariablesRequest(DoorRequest request) => request != null && _towerVariablesRequest != 0 && request.Id == _towerVariablesRequest;

        // The variables the tower asked for came, or could not be read: then its fields stay as they are, and the page says why.
        private void TowerVariablesRead(SessionId session, VariablesDoorRead read)
        {
            _towerVariablesRequest = 0;
            var reason = read.Reason;
            if (read.Read)
            {
                // EditorsTakeVariables gives them, unless the drawing has ones this version cannot use: asking again would never end (review of Lote 8).
                LinkedPropertyOptions.ForPickTower(read.Registry, out var unreadable);
                if (unreadable == null) return;
                reason = unreadable;
            }

            _towerWithoutVariables = session;
            PickTower.Say("No se leyeron las variables del dibujo: " + (string.IsNullOrWhiteSpace(reason) ? "sin detalle." : reason.Trim()), failed: true);
        }

        private void TowerVariablesStopped(SessionId session)
        {
            _towerVariablesRequest = 0;
            _towerWithoutVariables = session;
            PickTower.Say("Se dejó de esperar a AutoCAD: los campos de la torre siguen sin las variables del dibujo.", failed: false);
        }

        // The page follows the drawing of its tower or, with a new one, the one the window presents.
        private bool TowerIsOf(SessionId session)
            => PickTower != null && (PickTower.OpenedSession ?? (PickTower.IsEditingTower ? null : Panel.PresentedSession)) == session;

        private void GiveTowerTemplates()
        {
            var session = PickTower.OpenedSession ?? Panel.PresentedSession;
            PickTower.SetDrawingTemplates(session.HasValue && _templatesOfDrawing.TryGetValue(session.Value, out var templates) ? templates : Array.Empty<DrawingCabeceraTemplate>());
            if (session.HasValue && _steelOfDrawing.TryGetValue(session.Value, out var steel)) PickTower.SetSteelTemplates(steel.Frames, steel.Beams); // Lote 16
            else PickTower.ForgetSteelTemplates(); // never the ones of another drawing
        }

        // Lote 16: a tower with steel, opened from a drawing whose templates of frames and beams were not read: they are read, without a word, to write it with them.
        private void NeedSteelTemplates(SessionId session)
        {
            GiveTowerTemplates();
            if (PickTower.WantsSteelTemplates && _templatesDoor != null && _inFlight == null && !_shortcutAsking && Panel.PresentedSession == session)
                ReadTemplates(TemplatesPageFor(session), quiet: true);
        }

        // Lote 16: the templates of frames and beams of each drawing, as its last read of «Plantillas» brought them; the tower offers them in «Túneles».
        private readonly Dictionary<SessionId, (IReadOnlyList<SteelFrameTemplate> Frames, IReadOnlyList<SteelBeamTemplate> Beams)> _steelOfDrawing = new();

        private void RememberSteelTemplates(SessionId session, DrawingTemplatesSnapshot snapshot)
        {
            _steelOfDrawing[session] = (snapshot.Frames.Select(entry => entry.Template).ToArray(), snapshot.Beams.Select(entry => entry.Template).ToArray());
            if (PickTower != null && TowerIsOf(session)) GiveTowerTemplates(); // RememberTemplates, before it, gave the tower a drawing without them
        }

        string IPickTowerPageHost.RequestSteelTemplates(bool quiet)
        {
            if (_templatesDoor == null) return quiet ? null : "Esta ventana no puede leer las plantillas del dibujo.";
            var session = PickTower.OpenedSession ?? Panel.PresentedSession;
            if (!session.HasValue || Panel.PresentedSession != session) return quiet ? null : "Abre en AutoCAD el dibujo de la torre para leer sus plantillas.";
            if (_inFlight != null || _shortcutAsking) return quiet ? null : DoorBusyText;
            ReadTemplates(TemplatesPageFor(session.Value), quiet);
            return null;
        }

        // ------------------------------------------------------------------ Lote 8: the tower opened, one more editor of the window

        private bool IsTowerOpened(SessionId session, string rackId)
            => PickTower != null && PickTower.IsEditingTower && PickTower.OpenedSession == session
               && string.Equals(PickTower.OpenedRackId, rackId, StringComparison.OrdinalIgnoreCase);

        private string TowerName => string.IsNullOrWhiteSpace(PickTower.OpenedName) ? PickTower.OpenedRackId : PickTower.OpenedName.Trim();

        /// <summary>
        /// Lote 15 (D-158): the page that shows the active rack. The editor of a tower is the page «Torre de picking», so the tower opened there is
        /// shown there when it is chosen in the list or selected in the drawing, as the editor of a Dinámico or a Push Back opened in the window
        /// shows its rack in the page of the rack. Any other rack, or a tower that is not the one opened, has the page of the rack and its offer.
        /// </summary>
        private RackCadWindowPage PageOfTheActiveRack => Panel.PresentedSession is { } session && IsTowerOpened(session, Panel.Browser.ActiveRackId)
            ? RackCadWindowPage.TorrePicking
            : RackCadWindowPage.Rack;

        /// <summary>
        /// Lote 15: over the tower opened and active, «Ver su BOM», as the page of a rack has it over the editor of a Push Back or a Dinámico. «Llevar al
        /// almacén…» is not there: a tower does not go to the warehouse (Lote 4).
        /// </summary>
        public bool ShowBomOfTower => PageOfTheActiveRack == RackCadWindowPage.TorrePicking;

        private bool PickTowerDraftState(SessionId session, string rackId, out bool writing, out bool dirty)
        {
            writing = dirty = false;
            if (!IsTowerOpened(session, rackId)) return false;
            writing = PickTower.IsWriting;
            dirty = PickTower.IsDirty;
            return true;
        }

        /// <summary>A tower of the page that is not in the drawing, in the notice of the close.</summary>
        internal const string NewTowerName = "una torre de picking nueva";

        // D-08: the tower of the drawing that is opened, with changes not written; a new one with changes is of the drawing in front (review of Lote 8),
        // as the drafts of the other editors.
        private IEnumerable<string> UnwrittenPickTowerNames(SessionId session)
            => PickTower == null || !(PickTower.IsDirty || PickTower.IsWriting) || !TowerIsOf(session) ? Enumerable.Empty<string>()
                : new[] { PickTower.IsEditingTower ? TowerName : PickTower.NameText.Trim() is { Length: > 0 } name ? name : NewTowerName };

        private void MarkTowerChanged() => PickTower.DrawingChange.MarkChanged(() => Contained(() =>
        {
            var refusal = RequestPickTowerRead(PickTower.OpenedRackId, reread: true);
            if (refusal != null) Say(refusal, failed: true);
        }));

        // RACKTORRE, inside the command: the page, as a click on its card.
        private void ShowPickTowerByShortcut(RackCadShortcutAsk ask) => OpenPickTowerPage();

        // ------------------------------------------------------------------ Lote 5: «Editar aquí» of a tower, and RACKEDITAR on one

        /// <summary>Whether the active rack of the list is a picking tower.</summary>
        public bool IsPickTowerRack =>
            string.Equals(RackList.KindOf(Panel.Browser.ActiveRackId), RackEmbedDocument.KindPickTower, StringComparison.OrdinalIgnoreCase);

        /// <summary>«Editar aquí» of a tower: a tower of the list and a door that reads and writes one.</summary>
        public bool ShowPickTowerOffer => IsPickTowerRack && _towerDoor != null;

        /// <summary>«Editar aquí» of the active tower: AutoCAD reads it (RACKTORREABRIR) and it opens in the page «Torre de picking».</summary>
        public void EditPickTowerHere()
        {
            Contained(() =>
            {
                var rack = Panel.Browser.ActiveRackId;
                if (ShowsOpenTowerWithChanges(rack) is string open)
                {
                    Say(open, failed: false);
                    return;
                }

                var refusal = RequestPickTowerRead(rack);
                if (refusal != null) Say(refusal, failed: true);
            });
        }

        // Review of Lote 5: the very tower opened, with changes not written: the page is shown and nothing is read (a read would refuse).
        private string ShowsOpenTowerWithChanges(string rack)
        {
            if (rack == null || !PickTower.IsEditingTower || !PickTower.IsDirty || PickTower.IsWaiting) return null;
            if (!string.Equals(PickTower.OpenedRackId, rack, StringComparison.OrdinalIgnoreCase) || PickTower.OpenedSession != Panel.PresentedSession) return null;
            ShowPage(RackCadWindowPage.TorrePicking);
            return PickTowerEditRules.AlreadyOpenText(PickTower.OpenedName);
        }

        // RACKEDITAR on a tower, inside the command: the page, and the read of the tower, which runs inside the command too.
        private void OpenPickTowerByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.RackId == null || !Panel.PresentedSession.HasValue)
            {
                ask.Said = "no hay una torre ni un dibujo en la ventana.";
                return;
            }

            ShowPage(RackCadWindowPage.TorrePicking);
            if (ShowsOpenTowerWithChanges(ask.RackId) is string open)
            {
                ask.Said = open;
                return;
            }

            var refusal = RequestPickTowerRead(ask.RackId);
            if (refusal != null) ask.Said = refusal;
        }

        // RACKEDITAR ended: what the read of THIS command did with the tower, for the command line (review of Lote 5).
        private void SayPickTowerByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.Said != null) return;
            var read = PickTower.LastRead;
            if (read == null || !string.Equals(read.RackId, ask.RackId, StringComparison.OrdinalIgnoreCase))
                ask.Said = PickTower.IsWaiting ? PickTower.WaitingText : RackCadShortcutRules.NotOpenedText;
            else if (read.Opens) ask.Said = "se abrió la torre «" + read.Name + "».";
            else ask.Said = read.Reason;
        }

        // The read of a tower: a refusal, or null when the request waits (or already answered, during the call).
        private string RequestPickTowerRead(string rack, bool reread = false)
        {
            var session = Panel.PresentedSession;
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            if (rack == null || !session.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            if (reread && PickTower.OpenedSession != session) return PickTowerEditRules.OtherDrawingOfText(PickTower.OpenedName);
            if (PickTower.OpenRefusal(reread) is string unwritten)
            {
                ShowPage(RackCadWindowPage.TorrePicking); // where the changes are
                return unwritten;
            }

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, false, session.Value, rack, null, null, IsPickTower: true);
            PickTower.RequestWaiting(id, PickTowerOperation.Read);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerDesign(new RackDoorRequest(id, session.Value, rack))
                         ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            PickTower.InsertStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // The answer of the read: only for the read that waits; the page opens the tower and is shown.
        private void OnPickTowerRead(PickTowerDesignRead read)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (read == null || request == null || !request.IsPickTower || request.IsWrite || read.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (read.Templates != null) RememberTemplates(request.Session, read.Templates); // Lote 8 (I-76)
                PickTower.ReadAnswered(read, request.Session);
                var answered = PickTower.LastRead ?? read; // the page may refuse what the read opened: a variable that gives nothing (Lote 8)
                if (answered.Opens) ShowPage(RackCadWindowPage.TorrePicking);
                else if (!IsPickTowerPage) Say(answered.Reason ?? string.Empty, failed: true);
                if (answered.Opens && PickTower.IsEditingTower) NeedSteelTemplates(request.Session); // Lote 16
            });
        }

        // The answer of «Actualizar»: only for the update that waits.
        private void OnPickTowerUpdated(PickTowerUpdated answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsPickTower || !request.IsWrite || request.RackId == null
                    || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                PickTower.UpdateAnswered(answer);
                if (answer.Written) TowerWritten(request.Session);
                if (!IsPickTowerPage) Say(answer.Message ?? string.Empty, failed: !answer.Written);
                RackList.RefreshStates();
            });
        }

        // Lote 8 (I-76): the drawing has the tower of the page: its template is of the drawing, and the page «Plantillas» reads its uses again.
        private void TowerWritten(SessionId session)
        {
            TemplatesDrawingChanged(session);
            RackTemplateWritten(session, PickTower.WrittenTemplate);
        }

        private void RaisePickTowerOffer()
        {
            OnPropertyChanged(nameof(IsPickTowerRack));
            OnPropertyChanged(nameof(ShowPickTowerOffer));
        }

        // The drawing of the tower opened in the page was closed: the page lets it go.
        private void PrunePickTowerOpened(Func<SessionId, bool> alive)
        {
            var session = PickTower?.OpenedSession;
            if (session.HasValue && !alive(session.Value)) PickTower.OpenedDrawingClosed();
        }

        // ------------------------------------------------------------------ the door (RACKTORREINSERTAR)

        // The waiting text of the window while the request of the page waits (Lote 5: the read and the update say their own).
        private string PickTowerWaitingText => PickTower.WaitingText;

        bool IPickTowerPageHost.HasInsertDoor => _towerDoor != null;

        bool IPickTowerPageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool IPickTowerPageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsPickTower;

        bool IPickTowerPageHost.IsPresented(SessionId session) => Panel.PresentedSession == session;

        SessionId? IPickTowerPageHost.Presented => Panel.PresentedSession;

        void IPickTowerPageHost.LeaveTower() => ShowPage(RackCadWindowPage.Rack);

        string IPickTowerPageHost.RequestTowerUpdate(SessionId session, string rackId, PickTowerRack rack, RackBomItemsWrite items, RackPropertiesWrite properties)
        {
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            if (Panel.PresentedSession != session) return PickTowerEditRules.OtherDrawingOfText(PickTower.OpenedName);
            if (_inFlight != null) return DoorBusyText;
            if (rack == null || !PickTowerRules.IsValid(rack)) return PickTowerEditRules.NothingToWriteText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session, rackId, null, rack.Name, IsPickTower: true);
            PickTower.RequestWaiting(id, PickTowerOperation.Update);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerUpdate(new PickTowerUpdateRequest(id, session, rackId, rack) { BomItems = items, Properties = properties })
                         ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            PickTower.InsertStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        void IPickTowerPageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void IPickTowerPageHost.ShowError(Exception exception) => ShowError(exception);

        string IPickTowerPageHost.RequestInsert(PickTowerRack rack, PickTowerViewSet views, string rackId, bool onlyMissing, RackBomItemsWrite items,
            RackPropertiesWrite properties)
        {
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            var session = Panel.PresentedSession;
            if (!session.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            if (rackId != null && PickTower.OpenedSession != session) return PickTowerEditRules.OtherDrawingOfText(PickTower.OpenedName);
            var request = new PickTowerInsertRequest(0, session.Value, rack, views) { RackId = rackId, OnlyMissing = onlyMissing, BomItems = items, Properties = properties };
            var refusal = PickTowerDoorRules.RefusalOf(request);
            if (refusal != null) return refusal;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22). No rack in it: that is an update.
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session.Value, null, null, null, IsPickTower: true);
            PickTower.InsertWaiting(id);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerInsert(request with { RequestId = id })
                         ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            PickTower.InsertStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // RACKTORREINSERTAR took the request (the window already marked it Started): the page says AutoCAD asks for the point.
        private void OnPickTowerRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsPickTower || !_inFlight.IsWrite || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                PickTower.InsertTaken(requestId);
                RaiseWaiting();
            });
        }

        // The answer: only for the request that waits.
        private void OnPickTowerInserted(PickTowerInserted answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsPickTower || !request.IsWrite || request.RackId != null || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                PickTower.InsertAnswered(answer, request.Session);
                if (answer.Inserted) TowerWritten(request.Session);
                // The page says it; from another page the message of the window says it too.
                if (!IsPickTowerPage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
                RackList.RefreshStates();
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions); Lote 5: the
        // page words it for what waited (an insertion, a read, an update).
        private void PickTowerStopped(bool drawingClosed)
        {
            var text = PickTower.StoppedText(drawingClosed);
            PickTower.InsertStopped(text);
            if (!IsPickTowerPage) Say(text, failed: false);
        }
    }
}
