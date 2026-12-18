using System;
using System.ComponentModel;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): «Nuevo › Torre de picking», the page of the window with the cross-section of a picking tower
    /// (<see cref="PickTowerPageViewModel"/>). The card «Torre de picking» of «Nuevo», RACKTORRE and «En la ventana» of the help open it. Its
    /// «Insertar en el dibujo…» is a request of the door like the others, with the rules of the page «Perfil estructural», its model: ONE in
    /// flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of
    /// a closed drawing; to RACKTORREINSERTAR. Without a door that implements <see cref="IRackCadPickTowerDoorPort"/>, the page describes and
    /// counts the tower and says it cannot write the drawing. Lote 5 (D-37, D-38): a tower of the list offers «Editar aquí» (RACKTORREABRIR, also
    /// inside RACKEDITAR), which opens it in the page, and the page writes it in place with «Actualizar en el dibujo» (RACKTORREAPLICAR); both
    /// are requests of the same door, with the same rules. Read: not a write, with its rack; update: a write with its rack; insertion: a write
    /// without one.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : IPickTowerPageHost
    {
        private IRackCadPickTowerDoorPort _towerDoor;

        /// <summary>The page «Torre de picking».</summary>
        public PickTowerPageViewModel PickTower { get; private set; }

        /// <summary>«Nuevo › Torre de picking» is shown.</summary>
        public bool IsPickTowerPage => _page == RackCadWindowPage.TorrePicking;

        /// <summary>Shows the page «Torre de picking» (the card of «Nuevo», RACKTORRE); what was typed stays. Contained, as every action of the window.</summary>
        public void OpenPickTowerPage()
        {
            Contained(() =>
            {
                if (IsPickTowerPage) PickTower.Shown();
                else ShowPage(RackCadWindowPage.TorrePicking);
            });
        }

        // Called once by the constructor: the page, the door, and what «Insertar en el dibujo…» follows.
        private void WirePickTower()
        {
            _towerDoor = _door as IRackCadPickTowerDoorPort;
            PickTower = new PickTowerPageViewModel(this);
            if (_towerDoor != null)
            {
                _towerDoor.PickTowerInserted += OnPickTowerInserted;
                _towerDoor.PickTowerRead += OnPickTowerRead; // Lote 5
                _towerDoor.PickTowerUpdated += OnPickTowerUpdated; // Lote 5
                _door.RequestStarted += OnPickTowerRequestStarted;
            }

            PropertyChanged += OnWindowChangedForPickTower;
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
            if (page == RackCadWindowPage.TorrePicking) Contained(() => PickTower.Shown());
        }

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
        private string RequestPickTowerRead(string rack)
        {
            var session = Panel.PresentedSession;
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            if (rack == null || !session.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            if (PickTower.OpenRefusal() is string unwritten)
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
                PickTower.ReadAnswered(read, request.Session);
                if (read.Opens) ShowPage(RackCadWindowPage.TorrePicking);
                else if (!IsPickTowerPage) Say(read.Reason ?? string.Empty, failed: true);
            });
        }

        // The answer of «Actualizar en el dibujo»: only for the update that waits.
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
                if (!IsPickTowerPage) Say(answer.Message ?? string.Empty, failed: !answer.Written);
                RackList.RefreshStates();
            });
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

        string IPickTowerPageHost.RequestTowerUpdate(SessionId session, string rackId, PickTowerSection section)
        {
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            if (Panel.PresentedSession != session) return PickTowerEditRules.OtherDrawingOfText(PickTower.OpenedName);
            if (_inFlight != null) return DoorBusyText;
            if (section == null || !PickTowerRules.IsValid(section)) return PickTowerEditRules.NothingToWriteText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session, rackId, null, section.Name, IsPickTower: true);
            PickTower.RequestWaiting(id, PickTowerOperation.Update);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerUpdate(new PickTowerUpdateRequest(id, session, rackId, section))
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

        string IPickTowerPageHost.RequestInsert(PickTowerSection section, PickTowerSheet sheet)
        {
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            var session = Panel.PresentedSession;
            if (!session.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            var refusal = PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(0, session.Value, section, sheet));
            if (refusal != null) return refusal;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22). No rack in it.
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session.Value, null, null, null, IsPickTower: true);
            PickTower.InsertWaiting(id);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerInsert(new PickTowerInsertRequest(id, session.Value, section, sheet))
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
                PickTower.InsertAnswered(answer);
                // The page says it; from another page the message of the window says it too.
                if (!IsPickTowerPage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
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
