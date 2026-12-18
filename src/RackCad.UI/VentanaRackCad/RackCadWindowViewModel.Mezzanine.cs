using System;
using System.ComponentModel;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 2): «Nuevo › Mezzanine», the page of the window with a mezzanine floor (<see cref="MezzaninePageViewModel"/>). The card
    /// «Mezzanine» of «Nuevo», RACKMEZZANINE and «En la ventana» of the help open it. Its «Insertar en el dibujo…» is a request of the door like
    /// the others, with the rules of the pages «Perfil estructural» and «Torre de picking», its models: ONE in flight for the whole window,
    /// numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of a closed drawing; to
    /// RACKMEZZANINEINSERTAR. Without a door that implements <see cref="IRackCadMezzanineDoorPort"/>, the page describes the floor, counts its
    /// pieces and says it cannot write the drawing. I-78 Lote 3: «Traer del dibujo…» (RACKMEZZANINEABRIR) and «Actualizar en el dibujo»
    /// (RACKMEZZANINEACTUALIZAR) are requests of the same door, with the same rules; the answer goes to the page with the drawing of the
    /// request, the one its block belongs to.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : IMezzaninePageHost
    {
        private IRackCadMezzanineDoorPort _mezzanineDoor;

        /// <summary>The page «Mezzanine».</summary>
        public MezzaninePageViewModel Mezzanine { get; private set; }

        /// <summary>«Nuevo › Mezzanine» is shown.</summary>
        public bool IsMezzaninePage => _page == RackCadWindowPage.Mezzanine;

        /// <summary>Shows the page «Mezzanine» (the card of «Nuevo», RACKMEZZANINE); what was typed stays. Contained, as every action of the window.</summary>
        public void OpenMezzaninePage()
        {
            Contained(() =>
            {
                if (IsMezzaninePage) Mezzanine.Shown();
                else ShowPage(RackCadWindowPage.Mezzanine);
            });
        }

        // Called once by the constructor: the page, the door, and what «Insertar en el dibujo…» follows.
        private void WireMezzanine()
        {
            _mezzanineDoor = _door as IRackCadMezzanineDoorPort;
            Mezzanine = new MezzaninePageViewModel(this);
            if (_mezzanineDoor != null)
            {
                _mezzanineDoor.MezzanineInserted += OnMezzanineInserted;
                _door.RequestStarted += OnMezzanineRequestStarted;
            }

            PropertyChanged += OnWindowChangedForMezzanine;
        }

        // Another request of the window waits, or not; the drawing presented changed: «Insertar en el dibujo…» follows.
        private void OnWindowChangedForMezzanine(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => Mezzanine?.HostChanged());
        }

        // From ShowPage: what the center shows follows the page.
        private void MezzaninePageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsMezzaninePage));
            if (page == RackCadWindowPage.Mezzanine) Contained(() => Mezzanine.Shown());
        }

        // RACKMEZZANINE, inside the command: the page, as a click on its card.
        private void ShowMezzanineByShortcut(RackCadShortcutAsk ask) => OpenMezzaninePage();

        // ------------------------------------------------------------------ the door (RACKMEZZANINEINSERTAR)

        // The waiting text of the window while the insertion of the page waits.
        private string MezzanineWaitingText => MezzanineDoorRules.WaitingTextOf(_mezzanineAction, _inFlight != null && _inFlight.Started);

        // The action of the request of the page that waits (insert, bring or update), for the waiting text of the window.
        private MezzanineDoorAction _mezzanineAction;

        bool IMezzaninePageHost.HasInsertDoor => _mezzanineDoor != null;

        bool IMezzaninePageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool IMezzaninePageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsMezzanine;

        SessionId? IMezzaninePageHost.PresentedSession => Panel.PresentedSession;

        void IMezzaninePageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void IMezzaninePageHost.ShowError(Exception exception) => ShowError(exception);

        string IMezzaninePageHost.Request(MezzanineDoorAction action, MezzanineDrawing drawing, string targetBlock, Guid targetDesign)
        {
            if (_mezzanineDoor == null) return MezzaninePageViewModel.NoDoorText;
            var session = Panel.PresentedSession;
            if (!session.HasValue) return MezzaninePageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;
            var refusal = MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(0, session.Value, drawing, action, targetBlock, targetDesign));
            if (refusal != null) return refusal;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22). No rack in it.
            // «Traer del dibujo…» only reads, but it waits as the others: one request of the window at a time.
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, true, session.Value, null, null, null, IsMezzanine: true);
            _mezzanineAction = action;
            Mezzanine.InsertWaiting(id, action);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = _mezzanineDoor.RequestMezzanineInsert(new MezzanineInsertRequest(id, session.Value, drawing, action, targetBlock, targetDesign))
                         ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            Mezzanine.InsertStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // RACKMEZZANINEINSERTAR took the request (the window already marked it Started): the page says AutoCAD asks for the point.
        private void OnMezzanineRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsMezzanine || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                Mezzanine.InsertTaken(requestId);
                RaiseWaiting();
            });
        }

        // The answer: only for the request that waits.
        private void OnMezzanineInserted(MezzanineInserted answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsMezzanine || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                Mezzanine.InsertAnswered(answer, request.Session);
                // The page says it; from another page the message of the window says it too.
                if (!IsMezzaninePage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions): the words of
        // its action (I-78 Lote 3: bringing and updating say their own).
        private void MezzanineStopped(bool drawingClosed)
        {
            var text = drawingClosed ? MezzanineDoorRules.DrawingClosedTextOf(_mezzanineAction) : MezzanineDoorRules.StoppedTextOf(_mezzanineAction);
            Mezzanine.InsertStopped(text);
            if (!IsMezzaninePage) Say(text, failed: false);
        }

        // From PruneDeadSessions: the page tied to a block of a drawing that was closed is tied to nothing (I-78 Lote 3).
        private void PruneMezzanineLink(IWorkspaceBrowserSummaryPort port)
        {
            var linked = Mezzanine?.LinkedSession;
            if (linked.HasValue && !IsAlive(port, linked.Value)) Mezzanine.LinkedDrawingClosed();
        }
    }
}
