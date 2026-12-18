using System;
using System.ComponentModel;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 1): «Nuevo › Torre de picking», the page of the window with the cross-section of a picking tower
    /// (<see cref="PickTowerPageViewModel"/>). The card «Torre de picking» of «Nuevo», RACKTORRE and «En la ventana» of the help open it. Its
    /// «Insertar en el dibujo…» is a request of the door like the others, with the rules of the page «Perfil estructural», its model: ONE in
    /// flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of
    /// a closed drawing; to RACKTORREINSERTAR. Without a door that implements <see cref="IRackCadPickTowerDoorPort"/>, the page describes and
    /// counts the tower and says it cannot write the drawing.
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

        // ------------------------------------------------------------------ the door (RACKTORREINSERTAR)

        // The waiting text of the window while the insertion of the page waits.
        private string PickTowerWaitingText =>
            _inFlight != null && _inFlight.Started ? PickTowerDoorRules.TakenText : PickTowerDoorRules.WaitingText;

        bool IPickTowerPageHost.HasInsertDoor => _towerDoor != null;

        bool IPickTowerPageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool IPickTowerPageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsPickTower;

        void IPickTowerPageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void IPickTowerPageHost.ShowError(Exception exception) => ShowError(exception);

        string IPickTowerPageHost.RequestInsert(PickTowerSection section, PickTowerSchematic schematic)
        {
            if (_towerDoor == null) return PickTowerPageViewModel.NoDoorText;
            var session = Panel.PresentedSession;
            if (!session.HasValue) return PickTowerPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            var refusal = PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(0, session.Value, section, schematic));
            if (refusal != null) return refusal;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22). No rack in it.
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session.Value, null, null, null, IsPickTower: true);
            PickTower.InsertWaiting(id);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _towerDoor.RequestPickTowerInsert(new PickTowerInsertRequest(id, session.Value, section, schematic))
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
                if (_inFlight == null || !_inFlight.IsPickTower || _inFlight.Id != requestId) return;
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
                if (answer == null || request == null || !request.IsPickTower || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                PickTower.InsertAnswered(answer);
                // The page says it; from another page the message of the window says it too.
                if (!IsPickTowerPage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions).
        private void PickTowerStopped(string text)
        {
            PickTower.InsertStopped(text);
            if (!IsPickTowerPage) Say(text, failed: false);
        }
    }
}
